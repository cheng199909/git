#ifndef _KEY_H
#define _KEY_H
#include <rthw.h>
#include <rtthread.h> 
#include "io_control.h" 


typedef enum key_type
{
	  NONE = 0,
		KEY_UP_PRESSED_DOWN,
	  KEY_DOWN_PRESSED_DOWN,
	  KEY_RIGHT_PRESSED_DOWN,
	  KEY_LEFT_PRESSED_DOWN,
	  SELECT_PRESSED_DOWN,

	  KEY_UP_LONG_PRESSED_DOWN,
	  KEY_DOWN_LONG_PRESSED_DOWN,
	  KEY_RIGHT_LONG_PRESSED_DOWN,
	  KEY_LEFT_LONG_PRESSED_DOWN,
	  SELECT_LONG_PRESSED_DOWN,

	  KEY_UP_DOUBLE_PRESSED,
	  KEY_DOWN_DOUBLE_PRESSED,
	  KEY_RIGHT_DOUBLE_PRESSED,
	  KEY_LEFT_DOUBLE_PRESSED,
	  SELECT_DOUBLE_PRESSED,
}key_type_t;

 
#define BTN_LEFT             rt_pin_read(BTN_M_START)
#define SELECT               rt_pin_read(PWR_ON_DET)
#define BTN_RIGHT            rt_pin_read(BTN_LCD_TOUCH_LOCK)



 

 
#endif
