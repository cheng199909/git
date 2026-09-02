#ifndef _PID_H
#define _PID_H
 
#include <rtthread.h>
typedef struct
{
	 float Sv;//用户设定值
	 float Pv;
	 float Kp;
	 float T;  //PID计算周期--采样周期
	 float Ki;
	 float Kd; 
	 float Ek;  //本次偏差
	 float Ek_1;//上次偏差
	 float SEk; //历史偏差之和
	 float Iout;
	 float Pout;
	 float Dout;
	 float OUT0;
	 float OUT;
	 uint32_t C10ms;
	 uint32_t pwmcycle;//pwm周期
	 uint32_t times;
}PID;


extern PID pid;                     //存放PID算法所需要的数据
void PID_Calc(PID* pid);            //pid计算
void PID_Calc_overshoot(PID* pid);  //pid计算-过冲处理
 
#endif
