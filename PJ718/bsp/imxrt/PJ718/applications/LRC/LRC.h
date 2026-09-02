#ifndef  _LRC_H
#define  _LRC_H
#include <rtthread.h>
#include <rtdevice.h>


void Cal_lrc( char *s, uint8_t len, char *lrc_hex);
void Cal_LRC( char *s, uint8_t len, char *lrc_hex);
rt_bool_t Is_LRC_Correct(const char *recv_lrc, const char *cal_lrc);
rt_bool_t Is_ADD_Correct(const char *res_add, const char *exp_add);
#endif
