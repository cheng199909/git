#include "i2c_devices.h"
#include <rthw.h>
#include <rtthread.h>
#include <rtdevice.h>
#include "eeprom.h"
#include <board.h>
#include "led.h"
#include "data_process.h"
extern int hwtimer_init(void);
extern int pump_pwm(void);
extern int CF4_task(void);

/*
changelogs:
	versions      changelogs                                        author
  v1.0.0   :     first release
	V1.0.1   :    optimize find range target < data[0][1]            yyt
	V1.1.1   :    lora work baud 115200; config baud 9600           why
*/


#define SW_VERSION  "V1.1.1"

int main(void)
{
		    rt_kprintf("\r\n========================================\r\n");
		    rt_kprintf("  PJ718 Software Version: %s\r\n", SW_VERSION);
		    rt_kprintf("  Compiled: %s\r\n", get_compile_time());
		    rt_kprintf("========================================\r\n\r\n");

		    if(get_ocotp_val())
				{
					    hwtimer_init();

					    i2c_eeprom();

					    i2c_devices_task();

					    wdt_task();

					    load_filter_params();

					    IR_task();

					    lcd_pwm();

					    pump_pwm();

					    IO_TASK();

					    #if MACHINE_718PRO
					    lora_module_task();
							#endif

					    btn_task();

							warning_task();

							ADC_task();

							vibration_task();

							led_task();

						  fatfs_init();
					    usb_msc();

	            lvgl_thread_init();

							rt_kprintf("all task started up....\n");
							/* Boot setpoint = first TCACTTEMP + 1 on main screen */
				}

				return 0;
}
