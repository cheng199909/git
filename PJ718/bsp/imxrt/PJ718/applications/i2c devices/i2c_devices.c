#include "i2c_devices.h"
#include "public.h"
#include <stdio.h>
#include "parameter.h"
#include "eeprom.h"
#include "io_control.h"
#include "./i2c/bsp_i2c.h"
#include "./delay/core_delay.h" 
#include "mpu6050.h"
#include <math.h>
#include "io_pwm.h"
#include "drv_bmp_280.h"
#include "drv_mcp3421_pipe_pressure.h"
#include "led.h"
#include "drv_ltc2943.h" 
/*
I2C3总线外设：   
BMP280 
陀螺仪
电量计

I2C1总线外设：
EEPROM
MCP3421
TOUCH
RTC

*/


/*************************外部变量及函数引用**************************/
extern opt_t get_ir_ops(void);

/*************************本地变量及函数引用**************************/
#define BATTERY_VOLUME           9080.0f
/* 邮箱控制块 */
struct rt_mailbox cal_mb;
/* 用于放邮件的内存池 */
static char mb_pool[128];
 
 /* MPU6050相关参数 */
#define MPU6050_DEBUG  0
static volatile uint8_t _motioin_status=DEV_STATIC;

 /* RTC相关参数 */
static  real_time_t real_time_data;
volatile uint8_t battery_percentage = 100; 
volatile uint8_t power_adapter_sta = 0;
volatile uint8_t charging_sta  = 0;
volatile float battery_voltage = 8.4f;
volatile float battery_capacity = 9010.0f;
volatile float battery_current = 1000.0f;
volatile float battery_temp = 0.0f;
static uint8_t acr_val[2]= {0xA6,0x10};
static char cur_atmp_buffer[8];
static uint8_t current_acr[2];
static uint8_t rtc_ram[2] = {0};
static BMP280_TypeDef_t bmp280_val;
static float pipe_pressure = 0.0f;
static rt_mutex_t i2c_mutex;
static uint8_t Year = 0, Month = 0, Day = 0,Week = 0;
static uint8_t Hour = 0, Minute = 0, Sec =0;
static uint8_t bat_monitor_thread_ready = 0;

uint8_t Get_Year(void)
{
	return Year;
}

uint8_t Get_Month(void)
{
	return Month;
}

uint8_t Get_Day(void)
{
	return Day;
}

uint8_t Get_Week(void)
{
	return Week;
}


uint8_t Get_Hour(void)
{
	return Hour;
}

uint8_t Get_Min(void)
{
	return Minute;
}

uint8_t Get_Sec(void)
{
	return Sec;
}


void Set_Year(int y)
{
	Year = y;
	rt_kprintf("year:%d\n",Year);
}

void Set_Month(int m)
{
	Month = m;
	rt_kprintf("Month:%d\n",Month);
}

void Set_Day(int d)
{
	Day = d;
	rt_kprintf("Day:%d\n",Day);
}

void Set_Week(int d)
{
	Week = d;
	rt_kprintf("Week:%d\n",Week);
}

void Set_Hour(int h)
{
	Hour = h;
	rt_kprintf("Hour:%d\n",Hour);
}


void Set_Min(int min)
{
	Minute = min;
	rt_kprintf("Minute:%d\n",Minute);
}

void Set_Sec(int sec)
{
	Sec = sec;
	rt_kprintf("Sec:%d\n",Sec);
}

rt_mutex_t get_i2c_mutex(void)
{
		return i2c_mutex;
} 

float get_cur_atm_pressure(void)
{
		return bmp280_val.true_pressure_KPa;
}

char* get_cur_atmP_ch(void)
{
	 return cur_atmp_buffer;//cur_atmp_buffer
}

float get_pipe_pressure(void)
{
		return pipe_pressure;
}

char* get_pipe_pressure_ch(void)
{
		static char pipe_pressure_ch[10];
	  snprintf(pipe_pressure_ch,sizeof(pipe_pressure_ch),"%.2f",pipe_pressure);
	  //rt_kprintf("pipe pressure:%s\n",pipe_pressure_ch);
	  return pipe_pressure_ch;
}

 /* 电量计相关函数 */
uint8_t* get_current_acr(void)
{
	  rt_kprintf("%x%x\n",current_acr[0],current_acr[1]); 
		return current_acr;
}

float get_battery_capacity(void)
{
		return battery_capacity;
}

float get_battery_voltage(void)
{
		return battery_voltage;
}

float get_battery_current(void)
{
		return battery_current;
}

float get_battery_temp(void)
{
		return battery_temp;
}

uint8_t get_bat_percentage(void)
{
		return battery_percentage;
}

uint8_t get_power_adpter_sta(void)
{
		return power_adapter_sta;
}

uint8_t get_charge_sta(void)
{
		return charging_sta;
}


 /* RTC相关函数 */
char* get_time(void)
{
		return real_time_data.real_time;
}
 
char* get_time_01(void)
{
		return real_time_data.real_time_01;
}

char* get_time_for_data_record(void)
{
		return real_time_data.time_for_data_record;
}

char* get_year_mon_day(void)
{
		return real_time_data.year_mon_day;
}

char* get_year(void)
{
		return real_time_data.year;
}

char* get_month(void)
{
		return real_time_data.month;
}


char* get_day(void)
{
		return real_time_data.day;
}

char* get_week(void)
{
		return real_time_data.week;
}

char* get_hour(void)
{
		return real_time_data.hour;
}

char* get_min(void)
{
		return real_time_data.min;
}

char* get_sec(void)
{
		return real_time_data.sec;
} 

uint8_t get_min_dec(void)
{
	  uint8_t res=0;
	  safe_atoi(real_time_data.min,&res,NULL);
		return res;
}


uint8_t get_sec_dec(void)
{
	  uint8_t res=0;
	  safe_atoi(real_time_data.sec,&res,NULL);
		return res;
}



 /* MPU6050相关函数 */
uint8_t get_motioin_status(void)
{
		return _motioin_status;
}

void set_motion_status(uint8_t val)
{
		_motioin_status = val;
}

//获取设备运动状态
uint8_t _get_motioin_status(float data0, float data1, float data2)
{
    static float prev_pitch = 0.0f;
    static float prev_roll  = 0.0f;
    static uint8_t first_run = 1;
    float delta_pitch, delta_roll;
    uint8_t status;

    (void)data2; /* yaw unused — gyro-only drifts without magnetometer */

    if (first_run)
    {
        prev_pitch = data0;
        prev_roll  = data1;
        first_run  = 0;
        return DEV_STATIC;
    }

    delta_pitch = fabs(data0 - prev_pitch);
    delta_roll  = fabs(data1 - prev_roll);

#if MPU6050_DEBUG
    rt_kprintf("pitch: %.4f\n", delta_pitch);
    rt_kprintf("roll:  %.4f\n", delta_roll);
    rt_kprintf("\n\n");
#endif

    prev_pitch = data0;
    prev_roll  = data1;

    if (delta_pitch >= 3.0f || delta_roll >= 3.0f)
        status = DEV_MOVING;
    else
        status = DEV_STATIC;

    return status;
}

/* Conversion Constants */
const float LTC2943_CHARGE_lsb = 0.34E-3f;
const float LTC2943_VOLTAGE_lsb = 1.44E-3f;
const float LTC2943_CURRENT_lsb = 29.3E-6f;
const float LTC2943_TEMPERATURE_lsb = 0.25f;
const float LTC2943_FULLSCALE_VOLTAGE = 23.6f;
const float LTC2943_FULLSCALE_CURRENT = 60E-3f;
const float LTC2943_FULLSCALE_TEMPERATURE = 510.0f;
const float RSENSE = 0.020f;

float LTC2943_code_to_coulombs(uint16_t adc_code, float resistor, uint16_t prescalar)
// The function converts the 16-bit RAW adc_code to Coulombs
{
  float coulomb_charge;
  coulomb_charge =  1000.0f*(float)((float)adc_code*(float)LTC2943_CHARGE_lsb*(float)prescalar*(float)50E-3f)/(resistor*4096.0f);
  coulomb_charge = coulomb_charge*3.6f;
  return(coulomb_charge);
}


float LTC2943_code_to_voltage(uint16_t adc_code)
// The function converts the 16-bit RAW adc_code to Volts
{
  float voltage;
  voltage = ((float)adc_code/(65535.0f))*LTC2943_FULLSCALE_VOLTAGE;
  return(voltage);
}

float LTC2943_code_to_current(uint16_t adc_code, float resistor)
// The function converts the 16-bit RAW adc_code to Amperes
{
  float current;
  current = (((float)adc_code-32767.0f)/(32767.0f))*((float)(LTC2943_FULLSCALE_CURRENT)/resistor);
  return(current);
}

float LTC2943_code_to_kelvin_temperature(uint16_t adc_code)
// The function converts the 16-bit RAW adc_code to Kelvin
{
  float temperature;
  temperature = adc_code*((float)(LTC2943_FULLSCALE_TEMPERATURE)/65535.0f);
  return(temperature);
}

float LTC2943_code_to_celcius_temperature(uint16_t adc_code)
// The function converts the 16-bit RAW adc_code to Celcius
{
  float temperature;
  temperature = adc_code*((float)(LTC2943_FULLSCALE_TEMPERATURE)/65535.0f) - 273.15f;
  return(temperature);
}


// The function converts the 16-bit RAW adc_code to mAh
float LTC2943_code_to_mAh(uint16_t adc_code, float resistor, uint16_t prescalar )
{
  float mAh_charge;
  mAh_charge = 1000.0f*(float)((float)adc_code*(float)LTC2943_CHARGE_lsb*(float)prescalar*(float)50E-3)/(resistor*4096.0f);
  return(mAh_charge);
}


static void get_pressure(int8_t *read_buf)
{
		 int32_t val = 0;
		 float res = 0.0f;
		 float cur_pressure = 0.0f;
	   #if 0
     rt_kprintf("\nread_buf[0]:%#x\n",read_buf[0]&0xff);
	   rt_kprintf("\nread_buf[1]:%#x\n",read_buf[1]&0xff);
	   rt_kprintf("\nread_buf[2]:%#x\n",read_buf[2]&0xff);
	   rt_kprintf("\nread_buf[3]:%#x\n",read_buf[3]&0xff);
	   #endif
	   if(read_buf[0]==0x00 && read_buf[1]==0x00 && read_buf[2]==0x00) 
		 {
		     return; //无效读数返回
		 }
		 if(read_buf[0]&0x02)
		 {
					 //rt_kprintf("\nnegative reading..\n"); 
					 val = (read_buf[0]&0x3)<<16|(read_buf[1]&0xFF)<<8|(read_buf[2]&0xFF);
					 val = val&0x3ffff;
					 //rt_kprintf("\nval:%#x\n",val);
					 val =  -((~val+1)&0x3ffff);
					 //rt_kprintf("\n~val:%#x\n",val);
					 res =  (val * 15.625f/1000.0f/8.0f);                //  除1000将uV转换为mV
					 //rt_kprintf("\nres:%.2f\n",res);
					 cur_pressure = 1.1765f*res + 0.5882f;               //  换算对应的压力值
					 pipe_pressure = cur_pressure;
			     //rt_kprintf("\nNpipe_pressure:%.2f\n",pipe_pressure);
		 }
		 else
		 {
					 //rt_kprintf("\nPositive reading..\n"); 
					 val = (read_buf[0]&0x1)<<16|(read_buf[1]&0xFF)<<8|(read_buf[2]&0xFF);
					 //rt_kprintf("val:%#x\n",val);
					 res = val * 15.625f/1000.0f/8;                      //  除1000将uV转换为mV
					 cur_pressure = 1.1765f*res + 0.5882f;
			     pipe_pressure = cur_pressure;
           //rt_kprintf("\nPpipe_pressure:%.2f\n",pipe_pressure);
		 }
}





ALIGN(RT_ALIGN_SIZE)
static char thread_i2c1_stack[8092];
static struct rt_thread thread_i2c1;
static void i2c1_task_entry(void *parameter)
{
	  rt_err_t result;
    /*初始化一个mailbox*/
    result = rt_mb_init(&cal_mb,
                        "cal_mb",                   /* 名称是mbt */
                        &mb_pool[0],                /* 邮箱用到的内存池是mb_pool */
                        sizeof(mb_pool) / 4,        /* 邮箱中的邮件数目，因为一封邮件占4字节 */
                        RT_IPC_FLAG_FIFO);          /* 采用FIFO方式进行线程等待 */
    if (result != RT_EOK)
    {
        rt_kprintf("init mailbox failed.\n");
        return ;
    }
		uint8_t value[2];
		uint16_t temp;
		uint8_t sta;
	  _cal_msg *msg_ptr;
	  struct rt_device *rtc_device;
		struct rt_device *mcp3421_device;
	  set_time_t* set_time;
	  set_time = get_set_time();
		int8_t read_buf[10]={0};
    uint8_t rtc_arc[2];
	  //RTC初始化
		rt_kprintf("RTC init!\n");
		rtc_device = rt_device_find("rtc");
	  if(RT_NULL != rtc_device)
	  {
			  rt_device_open( rtc_device, RT_DEVICE_OFLAG_RDWR); 
			  rt_kprintf("rtc device initialized!\n");
			  rtc_device->control(rtc_device,RT_DEVICE_CTRL_RTC_GET_RAM, rtc_ram);
				rt_kprintf("rtc_data:%x%x\n",rtc_ram[0],rtc_ram[1]);
	  }
		else
		{
				 rt_kprintf("rtc device not found!\n");
		}
#if 1
		//管路压力传感器初始化
    rt_kprintf("pipe pressure init!\n");
	  mcp3421_device = rt_device_find("mcp3421");
	  if(RT_NULL != mcp3421_device)
	  {
			  rt_device_open( mcp3421_device, RT_DEVICE_OFLAG_RDWR); 
			  rt_kprintf("pipe pressure initialized!\n");
	  }
		else
		{
				 rt_kprintf("pipe pressure not found!\n");
		}
#endif
	  while(1)
		{
						 //RTC读数
						 //如果时间被更改，将新的时间写入IC
						 if(set_time->time_changed_sta)
						 {
									set_time->time_changed_sta = RT_FALSE;
									rtc_device->control(rtc_device,RT_DEVICE_CTRL_RTC_SET_TIME, (set_time_t*)set_time);
						 }
						 rtc_device->control(rtc_device,RT_DEVICE_CTRL_RTC_GET_TIME, (real_time_t*)&real_time_data);
						 if(bat_monitor_thread_ready)
						 {
							   //rt_kprintf("current_acr:%x%x\n",current_acr[0],current_acr[1]);
								 rtc_device->control(rtc_device,RT_DEVICE_CTRL_RTC_SET_RAM, current_acr);
							   rtc_device->control(rtc_device,RT_DEVICE_CTRL_RTC_GET_RAM, rtc_arc);
						     //rt_kprintf("rtc_data:%x%x\n",rtc_arc[0],rtc_arc[1]);
						 }
					  
#if 1
						 //管路压力数据转换
						 sta = START_A_SINGLE_CONVERT|INIT_CONFIG; 
						 //rt_kprintf("sta:%x\n",sta);
						 mcp3421_device->control(mcp3421_device,RT_DEVICE_CTRL_MCP3421_SET_DATA,&sta);
						 rt_memset(read_buf,0,10);
						 mcp3421_device->control(mcp3421_device,RT_DEVICE_CTRL_MCP3421_GET_DATA,read_buf);
						 get_pressure(read_buf);
#endif
						 //满量程校准标气浓度写入EEPROM
             if (rt_mb_recv(&cal_mb, (void*)&msg_ptr,10) == RT_EOK)
						 {
							  switch(msg_ptr->id)
								{
									case 50:
									     {
											      value[0] = (msg_ptr->data>>8)&0xff;
														value[1] = msg_ptr->data&0xff;
														if(eeprom_i2c_write(CAL_GAS_50, value, 2) == RT_EOK) //将标气浓度值写入EEPROM
														{
																rt_memset(value, 0, 2);
																if(eeprom_i2c_read(CAL_GAS_50, 2, value) == RT_EOK)
																{
																		temp =(value[0]<<8)|value[1];
																}
														}
											 }
										   break;
									case 1000:
									     {
											      value[0] = (msg_ptr->data>>8)&0xff;
														value[1] = msg_ptr->data&0xff;
														if(eeprom_i2c_write(CAL_GAS_1000, value, 2) == RT_EOK) //将标气浓度值写入EEPROM
														{
																rt_memset(value, 0, 2);
																if(eeprom_i2c_read(CAL_GAS_1000, 2, value) == RT_EOK)
																{
																		temp =   (value[0]<<8)|value[1];
																}
														}
											 }
										   break;
									default :break;
								}
						 }
					  rt_thread_mdelay(500);
		}
}



ALIGN(RT_ALIGN_SIZE)
static char thread_i2c3_stack[4096];
static struct rt_thread thread_i2c3;
static void device_init(struct rt_device **device, const char *name)
{
    rt_kprintf("%s init!\n", name);
    *device = rt_device_find(name);
    if (*device != RT_NULL)
    {
        rt_device_open(*device, RT_DEVICE_OFLAG_RDWR);
        rt_kprintf("%s device initialized!\n", name);
    }
    else
    {
        rt_kprintf("%s device not found!\n", name);
    }
}



static void update_battery_status(struct rt_device *ltc2943_device)
{
    uint8_t bat_data[2];
    float bat_val;
    // 获取电池状态数据
    if (ltc2943_device->control(ltc2943_device, RT_DEVICE_CTRL_LTC2943_GET_ACR, bat_data) == RT_EOK)
    {
        bat_val = LTC2943_code_to_mAh(bat_data[0] << 8 | bat_data[1], RSENSE, 1024);
			  //rt_kprintf("bat_data:%x%x\n",bat_data[0],bat_data[1]);
			  //rt_kprintf("bat_val:%.2f mAh\n",bat_val);
        // 更新电池状态
        if (bat_val >= BATTERY_VOLUME)
        {
            ltc2943_device->control(ltc2943_device,RT_DEVICE_CTRL_LTC2943_SET_ACR, acr_val);		
            bat_val = BATTERY_VOLUME;
					  current_acr[0] = acr_val[0];
					  current_acr[1] = acr_val[1];
        }
				else
				{
						battery_capacity = bat_val;
						current_acr[0] = bat_data[0];
						current_acr[1] = bat_data[1];
				}
        // 计算电池百分比
        battery_percentage = (uint8_t)((battery_capacity / BATTERY_VOLUME) * 100.0f);
				//rt_kprintf("battery_percentage:%d%%\n",battery_percentage);
				bat_monitor_thread_ready = 1;
    }

    // 读取电池电压
    if (ltc2943_device->control(ltc2943_device, RT_DEVICE_CTRL_LTC2943_GET_VOL, bat_data) == RT_EOK)
    {
        battery_voltage = LTC2943_code_to_voltage(bat_data[0] << 8 | bat_data[1]);
			  //rt_kprintf("Battery voltage:%.2f V\n",battery_voltage);
    }

    // 读取温度
    if (ltc2943_device->control(ltc2943_device, RT_DEVICE_CTRL_LTC2943_GET_TEM, bat_data) == RT_EOK)
    {
        battery_temp = LTC2943_code_to_celcius_temperature(bat_data[0] << 8 | bat_data[1]);
    }

    // 读取电流
    if (ltc2943_device->control(ltc2943_device, RT_DEVICE_CTRL_LTC2943_GET_CUR, bat_data) == RT_EOK)
    {
        if (bat_data[0] != 0 && bat_data[1] != 0)
        {
            battery_current = LTC2943_code_to_current(bat_data[0] << 8 | bat_data[1], RSENSE) * 1000.0f;
        }
				//rt_kprintf("Current:%.2f mA\n",battery_current);
    }
		
		if((battery_voltage >=8.22f) && fabs(battery_current) < 300.0f && fabs(battery_current) > 0.0f )
		{
			 ltc2943_device->control(ltc2943_device,RT_DEVICE_CTRL_LTC2943_SET_ACR, acr_val);		
			 rt_kprintf("Charging done\n");
		}
}


static void update_charging_led(float battery_voltage, float battery_current)
{
    static rt_bool_t toggle_charging_led = true;

    if ((battery_voltage >= 8.3f) && (battery_current < 300.0f && battery_current > 0.0f))
    {
        led_on(CHG_INDIC);
    }
    else if (battery_current >= 300.0f)
    {
        toggle_charging_led = !toggle_charging_led;
        if (toggle_charging_led)
        {
            led_on(CHG_INDIC);
        }
        else
        {
            led_off(CHG_INDIC);
        }
				//rt_kprintf("Charging ....\n");
    }
}


static void i2c3_task_entry(void *parameter)
{
    struct rt_device *mpu6050_device = RT_NULL;
    struct rt_device *bmp280_device = RT_NULL;
    struct rt_device *ltc2943_device = RT_NULL;
    float data[3] = {0};
    uint8_t sta_ctr = 0, ctr_1s = 0;
    uint16_t update_battery = 0;
    uint8_t bat_data[2];
    // 设备初始化
    device_init(&mpu6050_device, "mpu6050");
    device_init(&bmp280_device, "bmp280");
    device_init(&ltc2943_device, "ltc2943");
    rt_bool_t mpu6050_ok = (mpu6050_device != RT_NULL) ? RT_TRUE : RT_FALSE;
    if(ltc2943_device)
		{
			 rt_kprintf("Reload ACR:%x%x\n",rtc_ram[0],rtc_ram[1]);
			 ltc2943_device->control(ltc2943_device,RT_DEVICE_CTRL_LTC2943_SET_ACR, rtc_ram);		
			 ltc2943_device->control(ltc2943_device, RT_DEVICE_CTRL_LTC2943_GET_ACR, bat_data);
			 rt_kprintf("bat_acr:%x%x\n",bat_data[0],bat_data[1]);
		}
    while (1)
    {
        extern uint8_t get_standby_sta(void);
        if(get_standby_sta())
        {
            // 获取陀螺仪状态数据
            if (mpu6050_ok)
            {
                rt_err_t dmp_ret = mpu6050_device->control(mpu6050_device, RT_DEVICE_CTRL_MPU_GET_DATA, (float *)data);
                if (dmp_ret == RT_EOK)
                {
                    ctr_1s++;
                    uint8_t motion_status = _get_motioin_status(data[0], data[1], data[2]);
                    if (motion_status == DEV_MOVING)
                    {
                        sta_ctr++;
                    }
                    if (ctr_1s > 1)
                    {
                        ctr_1s = 0;
                        _motioin_status = (sta_ctr >= 1) ? DEV_MOVING : DEV_STATIC;
                        sta_ctr = 0; // Reset motion counter
                    }
                }
            }
        }
        else
        {
            _motioin_status = DEV_MOVING;
            sta_ctr = 0;
        }

        // 更新电池状态每100次循环
        if (update_battery++ > 50)
        {
					 // rt_kprintf("update_battery\n");
            update_battery = 0;
            update_battery_status(ltc2943_device);
            //获取大气压数据
            bmp280_device->control(bmp280_device, RT_DEVICE_CTRL_BMP280_GET_DATA, (BMP280_TypeDef_t *)&bmp280_val);
            if(bmp280_val.true_pressure_KPa > 80.0f)
            {
              snprintf(cur_atmp_buffer, sizeof(cur_atmp_buffer), "%.1f", bmp280_val.true_pressure_KPa);
            }
            // 更新充电指示灯
            //update_charging_led(battery_voltage, battery_current);
        }
        rt_thread_mdelay(20); // Delay for 20 ms
    }
}




/*i2c设备任务初始化*/
void i2c_devices_task(void)
{
	  rt_kprintf("i2c_devices_task init...\n");
	  /* 创建电量获取任务 */
		rt_thread_init(&thread_i2c1,
                   "i2c1-task",
                   i2c1_task_entry,
                   RT_NULL,
                   &thread_i2c1_stack[0],
	                 sizeof(thread_i2c1_stack),3,5);
    rt_thread_startup(&thread_i2c1);

		rt_thread_init(&thread_i2c3,
                   "i2c3-task",
                   i2c3_task_entry,
                   RT_NULL,
                   &thread_i2c3_stack[0],
	                 sizeof(thread_i2c3_stack),6,20);  
    rt_thread_startup(&thread_i2c3); 
}
