#include <rtthread.h>
#include <rtdevice.h>
#include <board.h>
#include "public.h"
#include "parameter.h"
#include "io_control.h"
#include "IR-SF6.h"
#include "MainTask.h"
/* ****************************线程堆栈，优先级，时间片宏定义***************/
#define THREAD_STACK_SIZE 512
#define THREAD_PRIORITY   8
#define THREAD_TIMESLICE  500

 
float warning_base = 900.0f;

 


ALIGN(RT_ALIGN_SIZE)
static char thread_warning_stack[1024];
static struct rt_thread thread_warning;
/*sf6 预警任务---用于根据测量值的大小执行声光报警提示*/
static void sf6_beep_led_warning_entry(void *parameter)
{
	  static unsigned int interval = 100;
    static rt_bool_t buzzer_state = RT_FALSE;
	  static float des = 0.0f;
    static float dat = 0.0f;
	  rt_pin_mode(LED_R,PIN_MODE_OUTPUT);                    //指示灯初始化
		rt_pin_mode(LED_B,PIN_MODE_OUTPUT);                    //指示灯初始化 
	  des= (float)get_warning_val();
     
    while(1)
    {
			  if(get_measuring_sta())
        {
						//报警阈值
			      des = (float)get_warning_val();
            dat = safe_strtod(get_cur_mval_share(), 0.0);
						if (get_unit() == CCPERS)
						{
								des = get_warning_cc_float();
						}
						if (dat >= des)
						{
								if(get_light_sta())
								{
										 rt_pin_write(LED_B, buzzer_state ? PIN_HIGH : PIN_LOW);
										 rt_pin_write(LED_R, buzzer_state ? PIN_HIGH : PIN_LOW);
								}
								else
								{
											IO_off(LED_B);
											IO_off(LED_R);
								}
								if(get_beep_sta())
								{
										rt_pin_write(BEEP_PIN, buzzer_state ? PIN_HIGH : PIN_LOW);
								}
								else
								{
										IO_off(BEEP_PIN);
								}
								buzzer_state = !buzzer_state;
							  if (get_unit() == CCPERS)
								{
										float ratio;
										ratio = (des > 0.0f) ? (dat / des) : 1.0f;
										if (ratio > 4.0f)
										{
												interval = 80u;
										}
										else if (ratio > 2.0f)
										{
												interval = 160u;
										}
										else
										{
												interval = 300u;
										}
								}
								else
								{
							  if( dat > (des + 10))
								{
										warning_base = 1000;
								}

								else if( dat > (des + 20))
								{
										warning_base = 1100;
								}

								else if( dat > (des + 30))
								{
										warning_base = 1200;
								}

								else if( dat > (des + 40))
								{
										warning_base = 1300;
								}

								else if( dat > (des + 50))
								{
										warning_base = 1400;
								}

								else if( dat > (des + 60))
								{
										warning_base = 1500;
								}

								else if( dat > (des + 70))
								{
										warning_base = 1600;
								}

								// 根据当前读数调整报警的频率
								interval = (unsigned int)(warning_base / dat);//根据当前浓度值实时调整警报频率
								}
								if (interval < 30)   interval = 30;    // 最快 30ms

						}
						else
						{
								IO_off(BEEP_PIN);
								IO_off(LED_B);
								IO_off(LED_R);
						}
				}
				else
				{
							  IO_off(BEEP_PIN);
								IO_off(LED_B);
								IO_off(LED_R);
				}
        rt_thread_mdelay(interval);
    }
}
 



/*报警任务初始化*/
void warning_task(void)
{
	  rt_kprintf("warning_task init....\n");
		/* 创建声光报警任务 */
		rt_thread_init(&thread_warning,
                   "beep_led_warning_task",
                   sf6_beep_led_warning_entry,
                   RT_NULL,
                   &thread_warning_stack[0],
                   sizeof(thread_warning_stack),7,15);
    rt_thread_startup(&thread_warning);
}


int set_warning_interval(int argc, char** argv)
{
	  char *endptr; 
    if (argc > 1)
	  {
				  rt_kprintf("%s\n",*argv);
			    warning_base = strtod(argv[1], &endptr);
					if (*endptr != '\0') 
					{
						rt_kprintf("Invalid input: %s\n",get_cur_mval_share());
						warning_base = 0.0; // 设置默认值或采取其他错误处理措施
					}		   
			    rt_kprintf("Set OK\n");
		} 
    return 0;
}
MSH_CMD_EXPORT(set_warning_interval, set_warning_interval); 
