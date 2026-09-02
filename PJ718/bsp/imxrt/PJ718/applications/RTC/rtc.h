#ifndef _RTC_H
#define _RTC_H
#include <rtthread.h>
typedef struct time_t
{
		char real_time[40];
	  char real_time_01[40];
	  char time_for_data_record[40];
	  char year_mon_day[20];
	  char year[5];
	  char month[3];
	  char day[3];
	  char hour[3];
	  char min[3];
	  char sec[3];
	  char week[3];
}real_time_t;

typedef struct set_time
{
	  rt_uint8_t data0[4];
	  rt_uint8_t data1[4];
	  rt_bool_t time_changed_sta;
}set_time_t;

uint8_t get_sec_dec(void);
uint8_t get_min_dec(void);
char* get_year(void);
char* get_month(void);
char* get_day(void);
char* get_week(void);
char* get_hour(void);
char* get_min(void);
char* get_sec(void);
char* get_time(void);
char* get_time_01(void);
#endif
