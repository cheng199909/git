#include "pid.h"
#include <rthw.h>
#include "math.h" 
#include "public.h" 
#include "io_control.h"
#include "IR-SF6.h" 
#include "i2c_devices.h"
 
PID pid_50;     //存放PID算法所需要的数据
PID pid_1000;   //存放PID算法所需要的数据
uint16_t Kms50;
uint16_t Kms1000;


void PID_Calc(PID* pid)                     //pid计算
{
	  static uint8_t _50_ppm=0;
	  static uint8_t _1000_ppm=0;
		float DelEk;
		float out;
		if(pid->C10ms<(pid->T))                //计算周期未到
		{
			return;
		}
		pid->Ek = pid->Sv - pid->Pv;           //得到当前的偏差值

		pid->Pout = pid->Kp * pid->Ek;         //比例输出

		DelEk = pid->Ek - pid->Ek_1;           //最近两次偏差之差

		pid->SEk += pid->Ek;                   //历史偏差总和
    
		//积分抗饱和
		if(pid == &pid_50)
		{
				if(pid->Pv >=40.0f && _50_ppm == 0)
				{
					  _50_ppm = 1;
						pid->SEk = 5;
				}
		}
		if(pid == &pid_1000)
		{
				if(pid->Pv >=40.0f && _1000_ppm == 0)
				{
					  _1000_ppm = 1;
						pid->SEk = 10;
				}
		}

	  	 
		pid->Iout = pid->SEk * pid->Ki;         //积分输出

		pid->Dout = pid->Kd * DelEk;            //微分输出
    
		out= pid->Pout+ pid->Iout+ pid->Dout;
		
		if(out>pid->pwmcycle)
	  {
		    pid->OUT=pid->pwmcycle;
		}
		else if(out<0)
		{
		    pid->OUT=pid->OUT0; 
		}
		else
		{
		    pid->OUT=out;
		}

	  pid->Ek_1 = pid->Ek;  //更新偏差
		pid->C10ms=0;
}



//PID相关参数初始化
void PID_Init(PID* pid)
{
	if(pid == &pid_1000)
	{
			pid->Sv = 42.0f;            //用户设定温度
	    pid->Kp = 79.0f;            //比例系数
	    pid->T = 5000.0f;           //PID计算周期
      pid->Ki = 0.85f;            //积分常数
	    pid->Kd = 300.0f;           //微分常数
	    pid->pwmcycle = 500;        //pwm周期1000*5
	    pid->OUT0 = 5;
	}
  else if (pid==&pid_50)
	{
	    pid->Sv = 42.0f;        //用户设定温度
	    pid->Kp = 59.5f;        //比例系数
	    pid->T = 10000.0f;       //PID计算周期
      pid->Ki = 0.85f;        //积分常数
	    pid->Kd = 300.0f;       //微分常数
	    pid->pwmcycle = 500;    //pwm周期1000*5
	    pid->OUT0 = 5;
	}
}

//pid输出脚初始化
void PIDOUT_init()
{
	   rt_pin_mode(_50PPM_HEAT_PIN,PIN_MODE_OUTPUT);
	   rt_pin_mode(_1000PPM_HEAT_PIN,PIN_MODE_OUTPUT);

	   rt_pin_write(_50PPM_HEAT_PIN,PIN_HIGH);
	   rt_pin_write(_1000PPM_HEAT_PIN,PIN_HIGH);
	   pid_50.Pv = atof(Get_sensor_temperature(get_ir1_handler())); 
	   pid_1000.Pv = atof(Get_sensor_temperature(get_ir2_handler())); 
}


void PID_out(PID* pid)  //输出PID运算结果到负载
{
    static uint16_t pw;
	  pw++;
		if(pw >= pid->pwmcycle)   
		{
		    pw=0;
		}

	  if( pw < pid->OUT)
	  {
		   if(pid == &pid_50)
		   {
					 rt_pin_write(_50PPM_HEAT_PIN,PIN_HIGH);//加热
			 }
	     else if(pid == &pid_1000)
			 {
					rt_pin_write(_1000PPM_HEAT_PIN,PIN_HIGH);//加热
			 }
	  }
	  else
	  {
		   if(pid == &pid_50)
			 {
					rt_pin_write(_50PPM_HEAT_PIN,PIN_LOW);//停止加热
			 }
	     else if(pid == &pid_1000)
			 {
					rt_pin_write(_1000PPM_HEAT_PIN,PIN_LOW);//停止加热
			 }
	  }
}
 
void read_temperature_50(void) 
{
	  if(Kms50<20)  return ;
		pid_50.Pv = atof(Get_sensor_temperature(get_ir1_handler())); 
	  Kms50=0;	
}

void read_temperature_1000() 
{
		if(Kms1000<20)  return ;
		pid_1000.Pv = atof(Get_sensor_temperature(get_ir2_handler())); 
		//rt_kprintf("pid_1000.Pv: %.2f\n",pid_1000.Pv);
		Kms1000=0;
}


/*pid 任务*/
ALIGN(RT_ALIGN_SIZE)
static char thread_pid_stack[2048];
static struct rt_thread thread_pid;
static void pid_thread_entry(void *parameter)
{
	   PID_Init(&pid_50);
     while (1)
     {
			      if(get_battery_current()<0.0f)
						{
								read_temperature_50();  
								Kms50++;
								if((pid_50.Pv<42.0f) && get_ir1_handler()->is_IR_exist)
								{
										 pid_50.C10ms++;
										 PID_Calc(&pid_50);
										 PID_out(&pid_50);
								}
								else if(pid_50.Pv==0.0f)
								{
										rt_pin_write(_50PPM_HEAT_PIN,PIN_LOW); //停止加热
								}
								else
								{
										rt_pin_write(_50PPM_HEAT_PIN,PIN_LOW); //停止加热
								}
						}
						else
					  {
									rt_pin_write(_50PPM_HEAT_PIN,PIN_LOW); //停止加热
					  }
            rt_thread_mdelay(5);
      }
}


/*pid 任务*/
ALIGN(RT_ALIGN_SIZE)
static char pid_thread_entry_1000[2048];
static struct rt_thread thread_pid_1000;
static void pid_1000_thread_entry(void *parameter)
{ 
	   PID_Init(&pid_1000);
     while (1)
     {
			       if(get_battery_current()<0.0f)
						 {
						     read_temperature_1000();  
								 Kms1000++;
								 if((pid_1000.Pv<42.0f) &&get_ir2_handler()->is_IR_exist)
								 {
										 pid_1000.C10ms++;
										 PID_Calc(&pid_1000);
										 PID_out(&pid_1000);		
								 }
								 else if(pid_1000.Pv==0.0f)
								 {
										rt_pin_write(_1000PPM_HEAT_PIN,PIN_LOW); //停止加热
								 }
								 else
								 {
										rt_pin_write(_1000PPM_HEAT_PIN,PIN_LOW); //停止加热
								 }
						 }
						 else
						 {
									rt_pin_write(_1000PPM_HEAT_PIN,PIN_LOW); //停止加热
						 }
             rt_thread_mdelay(5);
      }
}


/*PID 任务  */
void pid_task(void)
{
	  PIDOUT_init(); 
	  #if 0
		/* 创建 PID 任务 */
		rt_thread_init(&thread_pid,
                   "thread_pid",
                   pid_thread_entry,
                   RT_NULL,
                   &thread_pid_stack[0],
                   sizeof(thread_pid_stack),7,15);
    rt_thread_startup(&thread_pid);
	 
	   
	  rt_thread_init(&thread_pid_1000,
                   "thread_pid_1000",
                   pid_1000_thread_entry,
                   RT_NULL,
                   &pid_thread_entry_1000[0],
                   sizeof(pid_thread_entry_1000),8,15);
    rt_thread_startup(&thread_pid_1000);
	   #endif 
}


//int set_50ppm_pid(int argc, char** argv)
//{
//	  float kp=0.0,ki=0.0,kd=0.0;
//    if (argc > 1)
//	  {
//				 rt_kprintf("%s\n",*argv);
//			   kp = atof(argv[1]);
//			   ki = atof(argv[2]);
//				 kd = atof(argv[3]);
//			   rt_kprintf("kp:%.2f\n ki:%.2f\n kd:%.2f\n",kp,ki,kd);
//			   pid_50.Kp = kp;
//			   pid_50.Ki = ki;
//			   pid_50.Kd = kd;
//			   rt_kprintf("Set OK\n");
//		} 
//    return 0;
//}
//MSH_CMD_EXPORT(set_50ppm_pid, set_50ppm_pid);


//int set_1000ppm_pid(int argc, char** argv)
//{
//	  float kp=0.0,ki=0.0,kd=0.0;
//    if (argc > 1)
//	  {
//				 rt_kprintf("%s\n",*argv);
//			   kp = atof(argv[1]);
//			   ki = atof(argv[2]);
//				 kd = atof(argv[3]);
//			   rt_kprintf("kp:%.2f\n ki:%.2f\n kd:%.2f\n",kp,ki,kd);
//			   pid_1000.Kp = kp;
//			   pid_1000.Ki = ki;
//			   pid_1000.Kd = kd;
//			   rt_kprintf("Set OK\n");
//		} 
//    return 0;
//}
//MSH_CMD_EXPORT(set_1000ppm_pid, set_1000ppm_pid); 


//int Show_50ppm_Pid_Setting(void)
//{
//	   
//    rt_kprintf("pid_50.Kp:%.2f\n pid_50.Ki:%.2f\n pid_50.Kd:%.2f\n", pid_50.Kp,pid_50.Ki,pid_50.Kd); 
//    return 0;
//}
//MSH_CMD_EXPORT(Show_50ppm_Pid_Setting, Show_50ppm_Pid_Setting);


//int Show_1000ppm_Pid_Setting(void)
//{
//	   
//    rt_kprintf("pid_1000.Kp:%.2f\n pid_1000.Ki:%.2f\n pid_1000.Kd:%.2f\n", pid_1000.Kp,pid_1000.Ki,pid_1000.Kd); 
//    return 0;
//}
//MSH_CMD_EXPORT(Show_1000ppm_Pid_Setting, Show_1000ppm_Pid_Setting);
