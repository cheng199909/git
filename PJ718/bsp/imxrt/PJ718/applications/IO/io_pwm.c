#include <rtthread.h>
#include "io_pwm.h"
#include "drv_pwm.h"
#include "public.h"
#include "rtc.h" 
#include "pid.h"
#include "bsp_adc.h" 
#include "MainTask.h"
#include "parameter.h"
#include "mpu6050.h"
#include "io_control.h"
#include "lvgl_support.h"
#include "fsl_xbara.h"

extern char* get_flowrate_ch(void) ;
 

#define PERIOD(x)  ((uint32_t)((float)1/(float)(x)*1000000000))    //将PWM频率换算为对应的周期

#define LCD_PWM_DEV_NAME         "pwm4"  /* PWM外设 */
#define LCD_PWM_DEV_CHANNEL       0       /* PWM通道 */


#define MOTOR_PWM_DEV_NAME       "pwm1"   /* PWM外设 */
#define MOTOR_PWM_DEV_CHANNEL     3       /* PWM通道 */


#define PUMP_PWM_DEV_NAME        "pwm2"  /* PWM外设 */
#define PUMP_PWM_DEV_CHANNEL      3       /* PWM通道 */

#define LCD_PWM_FRE  100             //频率设置>=100Hz
#define PUMP_PWM_FRE 100            //频率设置>=100Hz


#define MPU6050_DEBUG 1  
static uint16_t standby_cnt = 0;
volatile static rt_bool_t _standy_sta =RT_FALSE ;

/*
fre: pwm频率
duty:占空比
*/
uint32_t set_pwm_pulse(uint32_t fre,uint8_t duty)
{
	    float i; 
			float duty_float;
			uint32_t pulse=0;
	    duty_float = (float)duty/(float)100;
	    i = (float)((float)1/(float)fre);
	    pulse = (uint32_t)(i*1000000000.0 * duty_float);
	    return pulse;
}

void reset_standby_cnt(void)
{
		standby_cnt = 0;
}

rt_bool_t get_standby_status(void)
{
		 return _standy_sta;
}



ALIGN(RT_ALIGN_SIZE)
static char thread10_stack[1024];
static struct rt_thread thread10;
static void thread10_entry(void *parameter)
{
	  struct rt_device_pwm *pwm_dev;      /* PWM设备句柄 */
	  //LCD PWM背光初始化 
	  static uint16_t tem = 0;
	  static int temp;
	  beep_msg msg;
    /*引脚复用*/
		IOMUXC_SetPinMux(IOMUXC_GPIO_AD_B1_08_FLEXPWM4_PWMA00,0U); 
		IOMUXC_SetPinConfig(IOMUXC_GPIO_AD_B1_08_FLEXPWM4_PWMA00,0x10B0u); 
	  
		/*XBARA初始化，链接PWM通道和外部引脚*/
		XBARA_Init(XBARA1);
		XBARA_SetSignalsConnection(XBARA1, kXBARA1_InputLogicHigh, kXBARA1_OutputFlexpwm1234Fault3);

    rt_uint32_t period, pulse, dir;

		period = PERIOD(LCD_PWM_FRE);          /* 周期为5ms，单位是ns*/
    dir = 1;                                /* PWM脉冲宽度值增减方向 */
    pulse = set_pwm_pulse(LCD_PWM_FRE,100);           /* PWM脉冲宽度ns */

    /* 查找设备*/
    pwm_dev = (struct rt_device_pwm *)rt_device_find(LCD_PWM_DEV_NAME);
    if (pwm_dev == RT_NULL)
    {
        rt_kprintf("pwm sample run failed! can't find %s device!\n", LCD_PWM_DEV_NAME);
        return  ;
    }

    /* 设置PWM周期和脉冲宽度默认值 */
    rt_pwm_set(pwm_dev, LCD_PWM_DEV_CHANNEL, period, pulse);
    /* 使能设备 */
    rt_pwm_enable(pwm_dev, LCD_PWM_DEV_CHANNEL);

		rt_kprintf("LCD pwm init ok :%s\n", LCD_PWM_DEV_NAME);
    while (1)
    {
			 //如果使能了背光待机，则根据设定的待机时间延时当前背光亮度，时间到后调低背光亮度到0
			 if(get_standby_sta()==1)
			 {
				   //根据背光待机时间设定同时设备设备没有使用时，时间到调低背光亮度
				   if((get_motioin_status()==DEV_STATIC))
					 {
						   //秒计数
						   if(tem!=get_sec_dec())
							 {
									tem=get_sec_dec();
									standby_cnt++;
								  //判断是否到达屏幕休眠时间
									if(standby_cnt == get_standby_time()*60)
									{
										  //rt_kprintf("enter standby...\n");
										  _standy_sta = RT_TRUE;
										  //发送屏幕息屏提示音
											msg.id = LOCK_TOUCH;
										  msg.user_data = 20;
										  rt_mq_send(get_beep_sem(),&msg,sizeof(beep_msg));
											pulse = set_pwm_pulse(LCD_PWM_FRE,0);
										  rt_pwm_set(pwm_dev, LCD_PWM_DEV_CHANNEL, period, pulse);
											
										  //关闭屏幕，如果当前是出于测量状态，将泵停止
                      if(get_measuring_sta())
											{
											      //rt_pin_write(PUMP_PIN,PIN_LOW);
											}
									}
							 }
				   }
					 else
					 {
						   _standy_sta = RT_FALSE;
							 standby_cnt=0;
					 }
					 
					 //背光进入待机后，如果屏幕被触摸或者设备有移动，则将背光待机背光时间复位到用户设定值，并将亮度调到背光设定值 
					 if(get_touch_sta()||(get_motioin_status()==DEV_MOVING))   
					 {
								set_touch_sta(0);
						    standby_cnt=0;
						    _standy_sta = RT_FALSE;
						    extern void set_motion_status(uint8_t val);
						    set_motion_status(DEV_STATIC);
						    //如果当前是出于测量状态，将泵启动
						    if(get_measuring_sta())
							  {
										rt_pin_write(PUMP_PIN,PIN_HIGH);
							  }
								pulse = set_pwm_pulse(LCD_PWM_FRE,get_lcd_brightness());
								//将背光调回到默认值
								rt_pwm_set(pwm_dev, LCD_PWM_DEV_CHANNEL, period, pulse);
								
					 }
			 }
			 //如果没有使能背光待机，则根据设定的背光亮度常亮
			 else if(get_standby_sta()==0)
			 {
				   _standy_sta = RT_FALSE;
					 if(temp!=get_lcd_brightness()) 
					 {
						  temp =get_lcd_brightness();
						  pulse = set_pwm_pulse(LCD_PWM_FRE,temp);
						  rt_pwm_set(pwm_dev, LCD_PWM_DEV_CHANNEL, period, pulse); 
					 }
			 }
       rt_thread_mdelay(20);
    }
}


/*
DQ端口PWM输出映射关系：
PWM1 (一个PWM有4个模块，每个模块有A,B两个通道)
Module 0 
通道号    引脚编号                      对应原理图控制通道          对应板子DQ输出通道
A0     GPIO_SD_B0_00       J4                CH2                        DQ5
B0     GPIO_SD_B0_01       J3                CH3                        DQ3    
 
Module 1
A1     GPIO_SD_B0_02       J1                CH4                        DQ1   
B1     GPIO_SD_B0_03       K1                CH5                        DQ7

Module 2
A2     GPIO_SD_B0_04       H2                BL(LCD背光)                /
B2     GPIO_SD_B0_05       J2                CH1                        DQ8      //做普通IO使用

Module 3
A3     GPIO_AD_B0_10       G13               G13-PWM1-A3              振动马达+  
B3     GPIO_AD_B0_11       G10               G10-PWM1-B3              振动马达-
*/


ALIGN(RT_ALIGN_SIZE)
static char thread11_stack[1024];
static struct rt_thread thread11;
static void thread11_entry(void *parameter)
{
	  float des = (float)get_warning_val();
    float dat = 0.0f;
	  struct rt_device_pwm *pwm_dev;      /* PWM设备句柄 */
    /*引脚复用*/
		gpio_pin_config_t PWM_pin_config;  
		//IO功能设置
		IOMUXC_SetPinMux(IOMUXC_GPIO_AD_B0_10_FLEXPWM1_PWMA03,0);   
		//配置IO引脚GPIO_AD_B0_10的功能
		//低转换速度,驱动能力为R0/6,速度为100Mhz，关闭开路功能，使能pull/keepr
		//选择keeper功能，下拉100K Ohm，关闭Hyst
		IOMUXC_SetPinConfig(IOMUXC_GPIO_AD_B0_10_FLEXPWM1_PWMA03,0x10B0u); 

		//IO功能设置
		IOMUXC_SetPinMux(IOMUXC_GPIO_AD_B0_11_FLEXPWM1_PWMB03,0);   
		//配置IO引脚GPIO_AD_B0_11的功能
		//低转换速度,驱动能力为R0/6,速度为100Mhz，关闭开路功能，使能pull/keepr
		//选择keeper功能，下拉100K Ohm，关闭Hyst
		IOMUXC_SetPinConfig(IOMUXC_GPIO_AD_B0_11_FLEXPWM1_PWMB03,0x10B0u); 

		 /*配置引脚为输出模式，默认电平位高电平*/
		PWM_pin_config.direction = kGPIO_DigitalOutput;
		PWM_pin_config.outputLogic = 0;
		PWM_pin_config.interruptMode = kGPIO_NoIntmode;
		 
		GPIO_PinInit(GPIO1, (10U), &PWM_pin_config);
		GPIO_PinInit(GPIO1, (11U), &PWM_pin_config);
	  
		/*XBARA初始化，链接PWM通道和外部引脚*/
		XBARA_Init(XBARA1);
	  XBARA_SetSignalsConnection(XBARA1, kXBARA1_InputLogicHigh, kXBARA1_OutputFlexpwm1Fault0);
	  XBARA_SetSignalsConnection(XBARA1, kXBARA1_InputLogicHigh, kXBARA1_OutputFlexpwm1Fault1);
	  XBARA_SetSignalsConnection(XBARA1, kXBARA1_InputLogicHigh, kXBARA1_OutputFlexpwm1234Fault2);
	  XBARA_SetSignalsConnection(XBARA1, kXBARA1_InputLogicHigh, kXBARA1_OutputFlexpwm1234Fault3); 

    rt_uint32_t period, pulse, dir;

		period = 1000;         /* 周期为1/200，单位是ns*/
    dir = 1;            /* PWM脉冲宽度值增减方向 */
    pulse = 0;          /* PWM脉冲宽度ns */

    /* 查找设备*/
    pwm_dev = (struct rt_device_pwm *)rt_device_find(MOTOR_PWM_DEV_NAME);
    if (pwm_dev == RT_NULL)
    {
        rt_kprintf("vibration pwm run failed! can't find %s device!\n", MOTOR_PWM_DEV_NAME);
        return  ;
    }

    /* 设置PWM周期和脉冲宽度默认值 */
    rt_pwm_set(pwm_dev, MOTOR_PWM_DEV_CHANNEL, period, pulse);
    /* 使能设备 */
    rt_pwm_enable(pwm_dev, MOTOR_PWM_DEV_CHANNEL);	
    rt_kprintf("vibration initialized!\n");
		while(1)
		{
			  if(get_measuring_sta()&& get_vibration_sta()) 
				{
					  //报警阈值  
			      des =  (float)get_warning_val();
            //根据当前浓度值实时调整警报频率
					  //rt_kprintf("7.gasc:%s\n",get_cur_mval_share());
            dat = safe_strtod(get_cur_mval_share(),0.0); 
					  if(dat > des) 
						{
							    #if 0
					        conf_virbration_A.pwm_config.pulse += 10; 
					        if(conf_virbration_A.pwm_config.pulse>100) conf_virbration_A.pwm_config.pulse = 10;
							    #endif
									rt_pwm_set(pwm_dev, MOTOR_PWM_DEV_CHANNEL, period,1000); 
                  rt_thread_mdelay(100);
                  rt_pwm_set(pwm_dev, MOTOR_PWM_DEV_CHANNEL, period, 0); 
                  rt_thread_mdelay(100);									
						}
						else
						{
							    rt_pwm_set(pwm_dev, MOTOR_PWM_DEV_CHANNEL, period, 0); 
						}
	      }
		    else
		    {
						 rt_pwm_set(pwm_dev, MOTOR_PWM_DEV_CHANNEL, period, 0); 
			  }	
		    rt_thread_mdelay(10);
		}
}

uint8_t pwm_duty = 22;
void set_pump_pwm_duty(int argc, char**argv)
{
	   int res = 0;
	   if(argc<2)
			 return;
		 safe_atoi(argv[1],&pwm_duty,NULL);
		 rt_kprintf("set pump pwm duty:%d\n",pwm_duty);
}

MSH_CMD_EXPORT(set_pump_pwm_duty, set_pump_pwm_duty : set_pump_pwm_duty < duty>);

ALIGN(RT_ALIGN_SIZE)
static char thread_pump_pwm_stack[1024];
static struct rt_thread pwm_thread;
static void pwm_pump_thread(void *parameter)
{		
	  struct rt_device_pwm *pwm_dev;      /* PWM设备句柄 */ 
	  uint8_t i = 0;
		/*引脚复用*/
		IOMUXC_SetPinMux(IOMUXC_GPIO_SD_B1_02_FLEXPWM2_PWMA03,0U);        //M3
		IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B1_02_FLEXPWM2_PWMA03,0x10B0u); 
		/*XBARA初始化，链接PWM通道和外部引脚*/
		XBARA_Init(XBARA1);
	  XBARA_SetSignalsConnection(XBARA1, kXBARA1_InputLogicHigh, kXBARA1_OutputFlexpwm1Fault0);
	  XBARA_SetSignalsConnection(XBARA1, kXBARA1_InputLogicHigh, kXBARA1_OutputFlexpwm1Fault1);
	  XBARA_SetSignalsConnection(XBARA1, kXBARA1_InputLogicHigh, kXBARA1_OutputFlexpwm1234Fault2);
	  XBARA_SetSignalsConnection(XBARA1, kXBARA1_InputLogicHigh, kXBARA1_OutputFlexpwm1234Fault3); 
    rt_uint32_t period, pulse, dir;
		period = PERIOD(PUMP_PWM_FRE);                 				/* 周期为0.5，单位是ms*/
    dir = 1;                   										 				/* PWM脉冲宽度值增减方向 */
    pulse = pwm_duty;                										  /* PWM脉冲宽度ns */
    /* 查找设备*/
    pwm_dev = (struct rt_device_pwm *)rt_device_find(PUMP_PWM_DEV_NAME);
    if (pwm_dev == RT_NULL)
    {
        rt_kprintf("pump pwm run failed! can't find %s device!\n", PUMP_PWM_DEV_NAME);
        return  ;
    }
    /* 设置PWM周期和脉冲宽度默认值 */
    //rt_pwm_set(pwm_dev, PUMP_PWM_DEV_CHANNEL, period, pulse);
    /* 使能设备 */
		rt_pin_mode(PUMP_PIN,PIN_MODE_OUTPUT);                 //主板泵引脚初始化 
    rt_pwm_enable(pwm_dev, PUMP_PWM_DEV_CHANNEL);
		rt_kprintf("pwm_pump_initialized!\n"); 
    while (1)
    {
			     if(_standy_sta ==RT_FALSE)
					 {
					     if(get_measuring_sta()) 
							 {
										rt_pin_write(PUMP_PIN,PIN_HIGH);  
										if(get_pwm_working_mode()==0)      //精确测量模式占空比设置为22%
										{
												pulse = set_pwm_pulse(PUMP_PWM_FRE,get_pump_pwm());   // 占空比设置为22%
												/* 设置PWM周期和脉冲宽度 */
												rt_pwm_set(pwm_dev, PUMP_PWM_DEV_CHANNEL, period, pulse);
										}
										else if(get_pwm_working_mode() == 1)  //搜索模式占空比设置为100%
										{
												pulse = set_pwm_pulse(PUMP_PWM_FRE,get_pump_pwm());   // 占空比设置为get_pump_pwm()%
												/* 设置PWM周期和脉冲宽度 */
												rt_pwm_set(pwm_dev, PUMP_PWM_DEV_CHANNEL, period, pulse);
										}
										else
										{
												pulse = set_pwm_pulse(PUMP_PWM_FRE,get_pump_pwm());    
												/* 设置PWM周期和脉冲宽度 */
												rt_pwm_set(pwm_dev, PUMP_PWM_DEV_CHANNEL, period, pulse);
										}
										//rt_kprintf("flowrate:%s\n",get_flowrate_ch());
							 }
							 else
							 {
										rt_pin_write(PUMP_PIN,PIN_LOW);   
							 }
					 }
			     else
					 {
								rt_pwm_set(pwm_dev, PUMP_PWM_DEV_CHANNEL, period, 0);
					 }
					 
					 rt_thread_mdelay(200);
					 
    }
}




void lcd_pwm(void)
{
	  rt_kprintf("lcd_pwm init...\n");
		rt_thread_init(&thread10,
							 "lcd-pwm-task",
							 thread10_entry,
							 RT_NULL,
							 &thread10_stack[0],
							 sizeof(thread10_stack),3,5);
    rt_thread_startup(&thread10);
}


void vibration_task(void)
{
	  rt_kprintf("vibration_task init...\n");
		rt_thread_init(&thread11,
							 "vibration-task",
							 thread11_entry,
							 RT_NULL,
							 &thread11_stack[0],
							 sizeof(thread11_stack),1,5);
     rt_thread_startup(&thread11);
}



int pump_pwm(void)	
{
		rt_thread_init(&pwm_thread,
							 "pwm_pump_thread",
							 pwm_pump_thread,
							 RT_NULL,
							 &thread_pump_pwm_stack[0],
							 sizeof(thread_pump_pwm_stack),21,5);
     rt_thread_startup(&pwm_thread);
}