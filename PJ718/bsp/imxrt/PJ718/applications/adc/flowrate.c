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
#include <math.h>
#include "io_pwm.h"

static  float flowrate ;
static  char flowrate_ch[10];

float get_float_rate(void)
{
		return flowrate;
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
								val[i] = 0.2251f *(vol*vol*vol) - 0.633f*(vol*vol) + 0.7413f*vol - 0.2404f;   // y = 0.2251x^3 - 0.633x^2 + 0.7413x - 0.2404  多项式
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


