#include <rtthread.h>
#include <rtdevice.h>
#include "fsl_debug_console.h"
#include "fsl_iomuxc.h"
#include "fsl_gpio.h"  
#include "fsl_adc.h"
#include <stdio.h>  
#include "pad_config.h" 
#include "bsp_nvic.h"
#include "bsp_adc.h" 
#include "public.h"
#include "parameter.h"
#include <math.h>
#include "io_pwm.h"
#include "eeprom.h"

static  float flowrate ;
static  char flowrate_ch[10];
static  float flow_volt;
/* 流量计 7：四支进气标定里最接近平均曲线的一组。Q 单位 L/min */
static  float flow_a = 0.11292f;
static  float flow_b = -0.28310f;
static  float flow_c = 0.42907f;
static  float flow_d = -0.16131f;
static  uint8_t flow_cc_x100 = 10u;
static  uint8_t flow_cc_hold;
static  uint8_t flow_cc_saved;

float get_float_rate(void)
{
		return flowrate;
}

float get_flow_volt(void)
{
		return flow_volt;
}

float flow_from_volt(float volt)
{
		float q;
		q = ((flow_a * volt + flow_b) * volt + flow_c) * volt + flow_d;
		if (q < 0.0f)
		{
				q = 0.0f;
		}
		return q;
}

void flow_coeff_get(float *a, float *b, float *c, float *d)
{
		if (a != RT_NULL) { *a = flow_a; }
		if (b != RT_NULL) { *b = flow_b; }
		if (c != RT_NULL) { *c = flow_c; }
		if (d != RT_NULL) { *d = flow_d; }
}

void flow_coeff_set(float a, float b, float c, float d)
{
		flow_a = a;
		flow_b = b;
		flow_c = c;
		flow_d = d;
}

static int16_t flow_pack(float v)
{
		int n;
		n = (int)(v * 10000.0f + ((v >= 0.0f) ? 0.5f : -0.5f));
		if (n > 32767) { n = 32767; }
		if (n < -32768) { n = -32768; }
		return (int16_t)n;
}

static void flow_put_i16(uint8_t *buf, int16_t v)
{
		buf[0] = (uint8_t)(v & 0xFF);
		buf[1] = (uint8_t)((v >> 8) & 0xFF);
}

static int16_t flow_get_i16(const uint8_t *buf)
{
		return (int16_t)((uint16_t)buf[0] | ((uint16_t)buf[1] << 8));
}

void flow_coeff_save(void)
{
		uint8_t ab[4];
		uint8_t cd[4];
		uint8_t magic;
		flow_put_i16(ab, flow_pack(flow_a));
		flow_put_i16(ab + 2, flow_pack(flow_b));
		flow_put_i16(cd, flow_pack(flow_c));
		flow_put_i16(cd + 2, flow_pack(flow_d));
		magic = FLOW_MAGIC;
		(void)eeprom_i2c_write(FLOW_AB_ADDR, ab, 4);
		(void)eeprom_i2c_write(FLOW_CD_ADDR, cd, 4);
		(void)eeprom_i2c_write(FLOW_MAGIC_ADDR, &magic, 1);
}

void flow_coeff_load(void)
{
		uint8_t magic;
		uint8_t ab[4];
		uint8_t cd[4];
		magic = 0;
		if (eeprom_i2c_read(FLOW_MAGIC_ADDR, 1, &magic) != RT_EOK)
		{
				return;
		}
		if (magic != FLOW_MAGIC)
		{
				return;
		}
		if ((eeprom_i2c_read(FLOW_AB_ADDR, 4, ab) != RT_EOK) ||
		    (eeprom_i2c_read(FLOW_CD_ADDR, 4, cd) != RT_EOK))
		{
				return;
		}
		flow_a = (float)flow_get_i16(ab) / 10000.0f;
		flow_b = (float)flow_get_i16(ab + 2) / 10000.0f;
		flow_c = (float)flow_get_i16(cd) / 10000.0f;
		flow_d = (float)flow_get_i16(cd + 2) / 10000.0f;
}

static uint8_t flow_cc_clamp(uint8_t v)
{
		if ((v < 5u) || (v > 80u))
		{
				return 10u;
		}
		return v;
}

uint8_t get_flow_cc_x100(void)
{
		return flow_cc_x100;
}

void set_flow_cc_x100(uint8_t v)
{
		flow_cc_x100 = flow_cc_clamp(v);
}

void flow_cc_save(void)
{
		uint8_t v;
		v = flow_cc_x100;
		(void)eeprom_i2c_write(FLOW_CC_ADDR, &v, 1);
}

void flow_cc_load(void)
{
		uint8_t v;
		v = 0u;
		if (eeprom_i2c_read(FLOW_CC_ADDR, 1, &v) != RT_EOK)
		{
				flow_cc_x100 = 10u;
				return;
		}
		flow_cc_x100 = flow_cc_clamp(v);
}

uint8_t flow_cc_is_hold(void)
{
		return flow_cc_hold;
}

uint8_t flow_cc_saved_pwm(void)
{
		if (flow_cc_hold != 0u)
		{
				return flow_cc_saved;
		}
		return get_pump_pwm();
}

void flow_cc_set_saved_pwm(uint8_t pwm)
{
		flow_cc_saved = pwm;
}

void flow_cc_on_unit(uint8_t unit)
{
		if (unit == CCPERS)
		{
				if (flow_cc_hold == 0u)
				{
						flow_cc_saved = get_pump_pwm();
						flow_cc_hold = 1u;
				}
		}
		else if (flow_cc_hold != 0u)
		{
				set_pump_pwm(flow_cc_saved);
				flow_cc_hold = 0u;
		}
}

static void flow_cc_step(float q)
{
		uint8_t pwm;
		float target;
		float err;
		if (flow_cc_hold == 0u)
		{
				return;
		}
		if (q < 0.02f)
		{
				return;
		}
		target = (float)flow_cc_x100 / 100.0f;
		pwm = get_pump_pwm();
		err = q - target;
		if (err > 0.05f)
		{
				if (pwm > 6u)
				{
						pwm = (uint8_t)(pwm - 2u);
				}
		}
		else if (err > 0.015f)
		{
				if (pwm > 4u)
				{
						pwm--;
				}
		}
		else if ((err < -0.015f) && (pwm < flow_cc_saved) && (pwm < 100u))
		{
				pwm++;
		}
		set_pump_pwm(pwm);
}

char* get_flowrate_ch(void) 
{
	  snprintf(flowrate_ch,sizeof(flowrate_ch),"%.2f",flowrate);
		return flowrate_ch;
}



/*流量数据采集任务*/
ALIGN(RT_ALIGN_SIZE)
static char thread7_stack[2048];
static struct rt_thread thread7;
static void thread7_entry(void *parameter)
{
	  rt_uint32_t adc_val;
	  static uint8_t i = 0;
	  struct rt_adc_device* adc_device;
		static float val[10] = {0};
		static volatile double  vol = 0.0f; 
		static volatile double res1=0.0f; 
		char fr_buf[10] = {0};
		float flow = 0.0f;
		float temp = 0.0f;
		adc_device = (struct rt_adc_device*)rt_device_find("adc1");
	  if(RT_NULL != adc_device)
	  {
			  adc_device->ops->enabled(adc_device,ADC_FLOWRATE_CHANNEL,RT_TRUE);
	  }
		else
	 {
		    rt_kprintf("adc1 device not found!\n");
			  while(1){rt_thread_mdelay(1000);};
		}
    while (1)
    {
			      for(i=0;i<10;i++)
			      {
								adc_device->ops->convert(adc_device,ADC_FLOWRATE_CHANNEL,&adc_val);
								vol =(((float)adc_val)*(3.3f/4096.0f)); 
								snprintf(fr_buf,sizeof(fr_buf),"%.3f",vol);
							  //rt_kprintf("fr_buf :%s\n",fr_buf);
							  //rt_kprintf("7.fr_buf:%s\n",fr_buf);   
								vol = safe_strtod(fr_buf,0.0);
								flow_volt = (float)vol;
								val[i] = flow_from_volt((float)vol);
							  //rt_kprintf("val:%.2f\n",val[i]);
							  rt_thread_mdelay(50);
						}

				    sort_float(val,10);
						flow = 0.0f;
					  for(i=2;i<8;i++)
					  {
									flow += val[i];
					  }
					  temp = flow/6.0;
						//rt_kprintf("flowrate:%.2f\n",temp);
						extern rt_bool_t get_measuring_sta();
						if(get_measuring_sta())
						{
								if(temp>0.0f)
								{
									  flowrate = temp;//(3e-06 * temp * temp * temp - 0.0032 * temp * temp + 1.7919* temp -23.6)/1000.0;
									  flow_cc_step(flowrate);
								}
						}
					  else
						{
								flowrate = 0.0f;
						}
						rt_thread_mdelay(50);
    }
}



void ADC_task(void)
{
	  rt_kprintf("ADC_task init...\n");
	  //流量数据采集任务
	  rt_thread_init(&thread7,
                   "ADCf",
                   thread7_entry,
                   RT_NULL,
                   &thread7_stack[0],
                   sizeof(thread7_stack), 12, 10);
    rt_thread_startup(&thread7);
}


