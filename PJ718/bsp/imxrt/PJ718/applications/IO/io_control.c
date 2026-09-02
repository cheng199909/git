#include <rtdevice.h>
#include "io_control.h"
#include "parameter.h" 
#include "i2c_devices.h"
#include "eeprom.h"
#include "mpu6050.h"
#include "msg_box.h"
#include "i2c_devices.h"
#include "DIALOG.h"
#include "GUI.h"
#include "MainTask.h"
#include "./delay/core_delay.h"  
#include "./key/bsp_key.h" 
#include "io_pwm.h"
#include "ff.h"
#include "data_process.h"
#include "board.h" 
#include "led.h"
/**********************************************************************************************************
				                      外部引用
**********************************************************************************************************/
extern FIL* get_fileobj(void);

/**********************************************************************************************************
				                      本地变量
**********************************************************************************************************/
static rt_mq_t  _beep_mq;


rt_mq_t get_beep_sem(void)
{
    return _beep_mq;
}

/*
*********************************************************************************************************
*				                       函数
*********************************************************************************************************
*/
void IO_init(rt_base_t pin,rt_base_t mode)
{
	  switch(pin)
		{
			case PUMP_PIN:
				    rt_pin_mode(pin, mode);
			      break;
		  case BEEP_PIN:
						rt_pin_mode(pin,mode);
						break;
			
			case LED_PWR_ON:
						rt_pin_mode(pin,mode);
			      break;
			case PWR_ON_DET:
						rt_pin_mode(pin,mode);
						break;
			 
			default:break;				
		}
}

void IO_on(rt_base_t pin)
{
	  rt_pin_write(pin, PIN_HIGH);
}


void IO_off(rt_base_t pin)
{
	  rt_pin_write(pin, PIN_LOW);
}


void IO_toggle(rt_base_t pin,uint16_t ms)
{
	  rt_pin_write(pin, !rt_pin_read(pin));
	  rt_thread_mdelay(ms);
}



void beep(rt_base_t pin,uint16_t ms)
{
	  IO_on(pin);
    CPU_TS_Tmr_Delay_MS(ms);
	  IO_off(pin);
	  CPU_TS_Tmr_Delay_MS(ms);
}


void toggle_beep(uint8_t cnt,rt_base_t pin,uint16_t ms) 
{
		while(cnt--)
		{
				beep(pin,ms);
		}
}

void gpioPWM(int pin, int dutyCycle, int frequency) 
	{
    int periodMicroSeconds = 1000000 / frequency;           // 周期（微秒）
    int highTime = (periodMicroSeconds * dutyCycle) / 100;  // 高电平时间
    int lowTime = periodMicroSeconds - highTime;            // 低电平时间

    while (1) 
	  {                               // 持续输出 PWM 信号
        IO_on(pin);
        rt_thread_mdelay(highTime); // 保持高电平
        IO_off(pin);
        rt_thread_mdelay(lowTime);  // 保持低电平
    }
}

ALIGN(RT_ALIGN_SIZE)
static char thread9_stack[8192];
static struct rt_thread thread9;
static void thread9_entry(void *parameter)
{
	  static uint32_t cnt =0;
	  static uint8_t cur_sec=0;
	  static int8_t km=0;
	  static uint8_t count=0;
	  static uint8_t poweroff_cnt = 0;
	 
	  rt_pin_mode(LED_PWR_ON,PIN_MODE_OUTPUT);
		rt_pin_mode(LED_START_MS,PIN_MODE_OUTPUT);             //面板左边指示灯初始化
		rt_pin_mode(LED_LCD_LOCK,PIN_MODE_OUTPUT);             //屏幕锁定指示灯初始化
	  rt_pin_mode(BTN_LCD_TOUCH_LOCK,PIN_MODE_INPUT_PULLUP); //屏幕锁定按钮初始化
	  rt_pin_mode(PWR_ON_DET,PIN_MODE_INPUT_PULLUP);         //开机检测引脚初始化
	  rt_pin_mode(BTN_M_START,PIN_MODE_INPUT_PULLUP);        //面板左边测量按钮初始化
	  rt_pin_mode(BEEP_PIN,PIN_MODE_OUTPUT);                 //蜂鸣器引脚初始化
		rt_pin_mode(BAT_LOW_DET,PIN_MODE_INPUT);               //低电量检测引脚初始化  
	  rt_pin_write(LED_PWR_ON,1);
	 
		/* 初始化充电指示LED*/
	  rt_pin_mode(CHG_INDIC,PIN_MODE_OUTPUT);
    rt_pin_write(CHG_INDIC,PIN_LOW);
		#if 0
	  //bootloder中已初始化，APP中不需要再次初始化，防止开机后断电
	  rt_pin_mode(PWR_ONOFF,PIN_MODE_OUTPUT);                //软件开关机引脚初始化
		rt_pin_mode(LED_PWR_ON,PIN_MODE_OUTPUT);               //电源指示灯初始化
		rt_pin_write(LED_PWR_ON,1);
    rt_pin_write(PWR_ONOFF,1);
	  //由BOOTLODER控制
	  if(rt_pin_read(PWR_ON_DET)==0)
		{
			  rt_thread_mdelay(10);
			  if(rt_pin_read(PWR_ON_DET)==0)
				{
					   rt_pin_write(LED_PWR_ON,1);
						 rt_pin_write(PWR_ONOFF,1);
					   beep(BEEP_PIN,40);
					   rt_thread_mdelay(1000);
					   while(rt_pin_read(PWR_ON_DET)==0)
						 {
						    ;
						 }
				}
				else
				{
						while(1);
				}
		}
		#endif
    while (1)
    {
			    //如果自动关机被使能
			    if(get_power_off_sta()==1)
					{
						  //当设备没有被使用时
					    if((get_motioin_status()==DEV_STATIC))
							{
									if(cur_sec!=get_sec_dec())
									{
											cur_sec=get_sec_dec();
											cnt++;
										  //设定时间到达后执行关机动作
											if(cnt == get_power_off_time()*60)
											{
													 //关机前将当前电量信息写入EEPROM，备用--电池被移除再接入时用到
													 if(eeprom_i2c_write(BAT_ACR, get_current_acr(), 2)==RT_EOK)
													 {
																 rt_kprintf("BAT_ACR write OK!\n");
													 }
													 IO_on(BEEP_PIN);
													 rt_thread_mdelay(500);
													 IO_off(BEEP_PIN);
													 rt_pin_write(LED_PWR_ON,0);
													 rt_pin_write(PWR_ONOFF,0);	
													 Updated_NVIC_SystemReset();
											}
									}
							}
							//设备在使用，将关机计时器清零
							else
						  {
										cnt=0;
							}
							if(get_touch_status())
							{
								 cnt =0;
								 set_touch_status(RT_FALSE);
							}
					}
					//低电量检测
					if(rt_pin_read(BAT_LOW_DET)==0)
					{
								km++;
								if(km>5)
								{
										km= 0;
										set_low_bat(RT_TRUE);
								}
					}
				  //低电量提示
					if(get_low_bat())
					{
							count++;
							IO_toggle(LED_R,100);
							if(count>5)
							{
									count=0;
									lv_msgbox(_("low_bat"));
									poweroff_cnt++;
									if(poweroff_cnt>2)
									{
										   eeprom_i2c_write(BAT_ACR, get_current_acr(), 2);
											 rt_kprintf("BAT_ACR write OK!\n");
											 poweroff_cnt = 0;
											 rt_pin_write(LED_PWR_ON,0);
										   rt_enter_critical();
											 toggle_beep(10,BEEP_PIN,30);
										   rt_exit_critical();
											 rt_thread_mdelay(500);
											 rt_pin_write(PWR_ONOFF,0);
									}
							}
					}
					else
					{
							IO_off(LED_R); 
							count = 0;
							poweroff_cnt = 0;
					}
					rt_thread_mdelay(100);
    }
}





ALIGN(RT_ALIGN_SIZE)
static char thread10_stack[512];
static struct rt_thread thread10;
static void thread10_entry(void *parameter)
{
	beep_msg msg;
	_beep_mq = rt_mq_create("beep_mq",sizeof(beep_msg),sizeof(beep_msg)*1,RT_IPC_FLAG_FIFO);  
	if (_beep_mq == RT_NULL)
        return;
	while(1)
	{
	       if(rt_mq_recv(_beep_mq,&msg,sizeof(beep_msg),RT_WAITING_FOREVER)==RT_EOK)
				 {
					       rt_enter_critical();
					       switch(msg.id)
								 {
									  case TOUCH:
										     beep(BEEP_PIN,msg.user_data);
										     break;
										case LOCK_TOUCH:
										     beep(BEEP_PIN,msg.user_data);
										     break;
										case STANDBY:
												 beep(BEEP_PIN,msg.user_data);
										     break;
										case WARNNING:
											   ;
												 break;
										default:
												 break;
								 }
								 rt_exit_critical();
				 }
	}
}



void IO_TASK(void)
{
	  rt_kprintf("IO_TASK init...\n");
		rt_thread_init(&thread9,
							 "io-task",
							 thread9_entry,
							 RT_NULL,
							 &thread9_stack[0],
							 sizeof(thread9_stack),28, 20);
    rt_thread_startup(&thread9);

	  rt_thread_init(&thread10,
							 "beep-task",
							 thread10_entry,
							 RT_NULL,
							 &thread10_stack[0],
							 sizeof(thread10_stack),0,5);
    rt_thread_startup(&thread10);

}
