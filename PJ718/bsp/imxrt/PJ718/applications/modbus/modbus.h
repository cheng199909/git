#ifndef _DMT143_H
#define _DMT143_H
#include <rtthread.h>

typedef struct DMT143_DATA{
	float dft;  //'C
	float RH;   //%RH
	float dfat; //'C
	int h2o;  //ppm
	int error_status;
	int online_status;
	long error_code;
}dmt143_data_t;

typedef struct power
{
		uint8_t pwr_sta;
	  rt_bool_t charging_sta;
}power_t;


#define MDT143_SLAVE_ADDR   2

/********Measurement Data Registers***********/
#define DMT143_REG_RH       0x00
#define DMT143_REG_TDF      0x06
#define DMT143_REG_TDFA     0x0a
#define DMT143_REG_H2OPPM   0x14
#define NBTYES              2


/***************Status Registers*************/
#define ERROR_STATUS        0x200    //16bit integer  1 = no errors
#define ONLINE_STATUS       0x201    //16bit integer  1 = data available 0 = outputs frozen due to autoscal or purger 
#define ERROR_CODE          0x203    //32bit integer  0 = NO ERRORS

/*
Error Codes on Modbus Interface 
0     	No errors.
1     	Temperature measurement error. [44]
2 			Humidity measurement error. [45]
64 			Device settings corrupted. [50]
128   	Additional configuration settings corrupted. [51]
256 		Sensor coefficients corrupted. [52]
512 		Main configuration settings corrupted. [53]
2048 		Supply voltage out of range. [55]
65536 	Non-volatile memory read/write failure. [57]
131072 	Firmware checksum mismatch. [49]
If several errors are active at the same time, the Modbus Error Code register contains the sum
of currently active error codes.
*/
uint8_t get_pwr_sta(void);
rt_bool_t get_charging_sta(void);
int get_h2o(void);
float get_dfat(void);
float get_dft(void);
int get_error_status(void);
int get_onlinestatus(void);	
int get_error_code(void);
uint8_t validate_modbus_addr(uint8_t addr);
uint8_t get_powerboard_slave_addr(void);
uint8_t get_DMT143_slave_addr(void);
void set_powerboard_slave_addr(uint8_t addr);
void set_DMT143_slave_addr(uint8_t addr);
rt_thread_t get_modbus_thread(void);
#endif
