#include "io_control.h"
#include "A39-T433A21S1a.h"
#include "wireless.h"



void switch_wireless_tyep(enum wireless_type type)
{
	  rt_pin_mode(GET_PIN(1,31), PIN_MODE_OUTPUT);       //GET_PIN(1,31) J14
		switch((int)type)
		{
				case LORA:
					       rt_pin_write(GET_PIN(1,31), PIN_LOW);
								 break;
				case WIFI:
					       rt_pin_write(GET_PIN(1,31), PIN_HIGH);
				         
				         rt_pin_write(MOD1_PIN, PIN_HIGH);
				         rt_pin_write(MOD0_PIN, PIN_HIGH);
								 break;
		}
}
