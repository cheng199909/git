#ifndef _IO_CONTROL_H
#define _IO_CONTROL_H
#include <rtdevice.h>
#include "fsl_gpio.h"
#include "fsl_common.h"
#include "fsl_iomuxc.h"
#include "fsl_common.h"
#include "pad_config.h"
#include "drv_pin.h"


/*定义RED LED引脚*/
#define RED_LED_GPIO 	      GPIO2
#define RED_LED_GPIO_PIN 	  (30U)
#define RED_LED_IOMUXC	    IOMUXC_GPIO_B1_14_GPIO2_IO30

 

#define RED_LED_CONFIG_DATA             (SRE_0_SLOW_SLEW_RATE| \
																				DSE_6_R0_6| \
																				SPEED_1_MEDIUM_100MHz| \
																				ODE_0_OPEN_DRAIN_DISABLED| \
																				PKE_1_PULL_KEEPER_ENABLED| \
																				PUE_0_KEEPER_SELECTED| \
																				PUS_2_100K_OHM_PULL_UP| \
																				HYS_0_HYSTERESIS_DISABLED)   

#define RED_LED_INIT()              {                                                                                  \
                                        IOMUXC_SetPinMux(RED_LED_IOMUXC, 0U);                                          \
																				IOMUXC_SetPinConfig(RED_LED_IOMUXC, RED_LED_CONFIG_DATA);                      \
	                                      gpio_pin_config_t sw_config = {                                                \
																																				kGPIO_DigitalOutput,                           \
																																				0,                                             \
																																				kGPIO_NoIntmode,                               \
																																		   };                                              \
																				GPIO_PinInit(RED_LED_GPIO,  RED_LED_GPIO_PIN, &sw_config);                     \
																		} 

#define RED_LED_ON()                                          			                                                   \
																		{                                                                                  \
																				GPIO_PinWrite(RED_LED_GPIO, RED_LED_GPIO_PIN, true);                           \
																		}	
																		
#define RED_LED_OFF()                                          			                                                   \
																		{                                                                                  \
																				GPIO_PinWrite(RED_LED_GPIO, RED_LED_GPIO_PIN, false);                          \
																		}	
																		
#define GPIO_PWM            GET_PIN(3,4)      //P2   GPIO模拟PWM
#define PUMP_PIN  	 		    GET_PIN(1,20)     //L12  主板泵启动控制
#define BEEP_PIN  	 		    GET_PIN(1,25)     //M13  蜂鸣器
#define _12V_ONOFF_PIN      GET_PIN(1,1)      //H10   12V输出控制
#define _50PPM_HEAT_PIN     GET_PIN(3,27)     //C7   50PPM供电控制																		
#define PWR_ON_DET   		    GET_PIN(1,15)     //L10  开机检测
#define PWR_ONOFF    		    GET_PIN(1,0)      //M14  软件开关机

#define BTN_LCD_TOUCH_LOCK GET_PIN(1,28)      //H12  面板右边屏幕锁定按钮
#define BTN_M_START        GET_PIN(2,28)      //D13  面板左边测量按钮 
#define LED_LCD_LOCK       GET_PIN(1,30)      //L6   面板右边按键指示灯    
#define LED_R              GET_PIN(2,30)      //C14  面板左边指示灯1
#define LED_B              GET_PIN(2,24)      //A12  面板左边指示灯2
#define LED_PWR_ON   		   GET_PIN(2,31)      //B14  面板电源按键指示灯
#define LED_START_MS   	   GET_PIN(5,0)       //L6   面板左边按键指示灯          
#define CHG_INDIC          GET_PIN(2,26)	    //B13  充电闪烁控制
#define BAT_LOW_DET        GET_PIN(5,2)			  //L7   低电路状态检测 
#define WIRELESS_SWITCH    GET_PIN(1,31)			//J14  无线类型切换
#define DONE_PIN           GET_PIN(3,0)       //L5   硬件看门狗信号
#define WAKE_PIN           GET_PIN(3,3)       //M4
#define RS485_EN           GET_PIN(3,1)       //M5   50PPM 485收发

enum LED_START_M
{
     TOUCH =0,
	   LOCK_TOUCH,
	   WARNNING,
	   STANDBY,
};


typedef struct _beep_msg
{
		uint8_t id;
	  uint16_t user_data;
}beep_msg;	



rt_sem_t get_msg_sem(void);
rt_mq_t get_beep_sem(void);
void IO_init(rt_base_t pin,rt_base_t mode);
void IO_on(rt_base_t pin);
void IO_off(rt_base_t pin);
void IO_toggle(rt_base_t pin,uint16_t ms);
void beep(rt_base_t pin,uint16_t ms);
void toggle_beep(uint8_t cnt,rt_base_t pin,uint16_t ms);
#endif 
