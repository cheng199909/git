#include "pid-board.h"
#include "LRC.h"
#include "IR-SF6.h"
#include <string.h>
#include <stdio.h>
#include "MainTask.h"
#include "ctype.h"
#include "public.h"
#include "io_control.h"
#include "io_pwm.h"

#define PID_BOARD_UART_NAME            "uart8"      /* 串口设备名称--pid baord*/
static uint8_t to_slave_info = 0;
static char _50ppm_heater[5];
static char _1000ppm_heater[5];
static char pump_sta[5];
static rt_sem_t rx_sem;
static rt_device_t serial_ir = RT_NULL;
static float flowrate=0.0f;
static float pressure=0.0f;
static char flowrate_buffer[10];
static char pressure_buffer[10];

char* get_flowrate_ch(void)
{
		return flowrate_buffer;
}

char* get_pressure_ch(void)
{
		return pressure_buffer;
}

char* get_50ppm_heater_sta(void)
{
		return _50ppm_heater;
}

char* get_1000ppm_heater_sta(void)
{
		return _1000ppm_heater;
}

void set_heater_sta(uint16_t dev,uint8_t val)
{
		switch(dev)
		{
			case 50:
				      if(val)
							{
									rt_memset(_50ppm_heater,0,5); 
									sprintf(_50ppm_heater,"%s","1");
							}
							else
							{
									rt_memset(_50ppm_heater,0,5); 
									sprintf(_50ppm_heater,"%s","0");
							}
				     break;
			case 1000:
						  if(val)
							{
									rt_memset(_1000ppm_heater,0,5); 
									sprintf(_1000ppm_heater,"%s","1");
							}
							else
							{
									rt_memset(_1000ppm_heater,0,5); 
									sprintf(_1000ppm_heater,"%s","0");
							}	
		}
}


void set_pump_sta(int sta)
{
		if(sta)
		{
		    rt_memset(pump_sta,0,5); 
			  sprintf(pump_sta,"%s","1");
			  if(!get_standby_status())
				{
						rt_pin_write(LED_START_MS,1);	
						rt_pin_write(PUMP_PIN,1);	
				}
		}
		else
		{
				rt_memset(pump_sta,0,5); 
			  sprintf(pump_sta,"%s","0");
		    rt_pin_write(LED_START_MS,0);	
			  rt_pin_write(PUMP_PIN,0);	
		}
}



float get_airflowrate(void)
{
		return flowrate;
}

float get_pressure(void)
{
		return pressure;
}

/* 每收到一个字节产生一次中断并释放信号量通知任务接受 */
static rt_err_t uart8_input(rt_device_t dev, rt_size_t size)
{
    rt_sem_release(rx_sem);
    return RT_EOK;
}


/*
发送数据
*/
int uart8_send(char *buf, int len)
{
	  rt_size_t send_len = 0;
	  while(send_len != len)
		{
			//发送数据
			send_len = rt_device_write(serial_ir, 0, buf, len);
		}
    return send_len;
}



/*
数据接收
*/
static int data_receive(char *buf, int bufsz, int timeout, int bytes_timeout)
{
    int len = 0;
	  static uint8_t slash_cnt = 0;
	  static uint8_t lrc_cnt = 0;
    while(1)
    {
			  rt_sem_control(rx_sem, RT_IPC_CMD_RESET, RT_NULL);
        int rc = rt_device_read(serial_ir, 0, buf + len, bufsz);
        if(rc > 0)
        {
            timeout = bytes_timeout;
            len += rc;
            bufsz -= rc;
            if(bufsz == 0)
                break;
						if(*(buf + len)=='/')
						{
						   slash_cnt++;
						}
						if(slash_cnt==2)
						{
						     lrc_cnt++;
							   if(lrc_cnt==2)
								 {
//									    rt_kprintf("break out\n");
											lrc_cnt = 0;
									    slash_cnt = 0;
									    goto end;
								 }
						}
            continue;
        }
        if(rt_sem_take(rx_sem, rt_tick_from_millisecond(timeout)) != RT_EOK)
            break;
        timeout = bytes_timeout;
     }
		end:
    return len;
}

/*
串口8初始化
*/
static void uart8_init(void)
{
	   rx_sem = rt_sem_create("uart8 rx_sem",0,RT_IPC_FLAG_FIFO);
	   if(rx_sem)
		 {
				rt_kprintf("uart8 rx_sem created!\n");
		 }
		 /* 查找串口设备 */
     serial_ir = rt_device_find(PID_BOARD_UART_NAME);
     if (!serial_ir)
     {
        rt_kprintf("find %s failed!\n", PID_BOARD_UART_NAME);
        while(1){rt_thread_mdelay(1000);};
     }
		 else
		 {
				rt_kprintf("Found %s!\n",PID_BOARD_UART_NAME);
		 }
		 
		 /* 以读写和使能中断方式打开串口设备 */
     rt_device_open(serial_ir, RT_DEVICE_OFLAG_RDWR | RT_DEVICE_FLAG_INT_RX);
		 /* 设置数据接收回调函数 */
		 rt_device_set_rx_indicate(serial_ir,uart8_input); 
		 
}



/*
数据解析
*/
rt_bool_t pid_board_data_parse(char* data)
{
	  char* data_ptr;
	  data_ptr = data;
	  rt_bool_t result = RT_FALSE;
	  static uint8_t i = 0,j=0,k=0,m=0;
	  char lrc_res[2];
	  char flowrate_ch[64];
	  static float flowrate_buff[10];
    //rt_kprintf("incoming data:%s\n",data);
	  Cal_LRC( data+1, rt_strlen(data+1)-2, lrc_res);
	  result = Is_LRC_Correct(data+strlen(data)-2,lrc_res);
	  if(result)
		{
			  rt_memset(flowrate_ch,0,64);
			  rt_memset(pressure_ch,0,64);
			  //来自从机的数据格式":F-xxx/P-xx/Y1Y2"   -->F-xxx流量数据；P-xx:压力数据; Y1Y2:LRC校验码
			  if((data_ptr = rt_strstr(data,"F-"))!=RT_NULL)
				{
					  for(j=0,i=0;*(data_ptr+2+i)!='/';)
						{
							    //if(isdigit(*(data_ptr+2+i))||data[i]=='.')
									{
										 flowrate_ch[j++] = *(data_ptr+2+i); 
									}
									//else
									{
											 //flowrate_ch[j] = ' ';
									}
									i++;
						}
				}
				
				data_ptr = data;
				if((data_ptr = rt_strstr(data,"P-"))!=RT_NULL) 
				{
						for(j=0,i = 0;*(data_ptr+2+i)!='/';)
						{
							    //if(isdigit(*(data_ptr+2+i))||data[i]=='.')
									{
										   pressure_ch[j++] = *(data_ptr+2+i); 
									}
									//else
									{
											 //pressure_ch[j] = ' ';
									}
									i++; 
						} 
				}
				flowrate = atof(flowrate_ch);
				rt_memset(flowrate_buffer,0,10);
				sprintf(flowrate_buffer,"%.2f",flowrate);
				pressure=atof(pressure_ch);
				rt_memset(pressure_buffer,0,10);
				sprintf(pressure_buffer,"%.2f",pressure);
        //rt_kprintf("flowrate:%.2f\npressure:%.2f\n",flowrate,pressure);
		}
		else
		{
				//rt_kprintf("data error!\n");
		}
		return result;
}



/*
数据接收任务
*/
ALIGN(RT_ALIGN_SIZE)
static struct rt_thread thread_pid_board;
static char thread_pid_board_stack[2048];
static void thread_pid_board_entry(void *parameter)
{
	  uint8_t i = 0;
	  uint16_t len =0;
	  char data_buff[64];
		uart8_init();
    while (1)
    {
			 //接收来自PID-BOARD的流量和压力数据
       len = data_receive(data_buff,sizeof(data_buff),1,10);  
			 if(len>5)
			 {
//				   for(i=0;i<len;i++)
//				   {
//								rt_kprintf("%#x...\n",data_buff[i]);
//					 }
					 pid_board_data_parse(data_buff);
				   rt_memset(data_buff,0,sizeof(data_buff));
			 }
    }
}


ALIGN(RT_ALIGN_SIZE)
static struct rt_thread thread_send_temp_msta;
static char thread_send_temp_msta_stack[2048];
static void send_temp_msta_entry(void *parameter)
{
	   char data_buff[64];
	   char send_data[64];
	   char lrc[2];
	   char ir1_temp[10];
	   char ir2_temp[10];
	   set_pump_sta(0);
	   set_heater_sta(50,0);
		 set_heater_sta(1000,0);	  
	   while(1)
		 {
			     //数据格式：:T50--1/T1000-18.6/PUMP-1/80
			     rt_memset(ir1_temp,0,10);
					 rt_memset(ir2_temp,0,10); 
			     rt_memset(send_data,0,64);
					 rt_memset(data_buff,0,64);
			     //如果传感器正常在线就发送温度数据，否则发送-1表示异常，从机停止为传感器加热
			     if(get_ir1_handler()->is_IR_exist)
					 {
								sprintf(ir1_temp,"%s",Get_sensor_temperature(get_ir1_handler()));
					 }
					 else
           {
								sprintf(ir1_temp,"%s","-1");
					 }
					 if(get_ir2_handler()->is_IR_exist)
					 {
								sprintf(ir2_temp,"%s",Get_sensor_temperature(get_ir2_handler()));
					 }
					 else
           {
								sprintf(ir2_temp,"%s","-1");
					 }
					 //发送温度/泵状态数据
					 sprintf(send_data,":T50-%s/T1000-%s/PUMP-%s/50ppmH-%s/1000ppmH-%s/",ir1_temp,ir2_temp,pump_sta,_50ppm_heater,_1000ppm_heater);
					 Cal_LRC( send_data+1, rt_strlen(send_data+1), lrc);
					 memcpy(data_buff,send_data,strlen(send_data));
					 memcpy(data_buff+strlen(send_data),lrc,2);
					 if(to_slave_info)
					 {
			        rt_kprintf("%s\n",data_buff);
					 }
					 uart8_send(data_buff,strlen(data_buff));
					 rt_thread_mdelay(500);
		 }
}

void pid_board_task(void)
{
	  //创建串口数据解析任务
		rt_thread_init(&thread_pid_board,
                   "data_parse-task",
                   thread_pid_board_entry,
                   RT_NULL,
                   &thread_pid_board_stack[0],
                   sizeof(thread_send_temp_msta_stack),2,10);
    rt_thread_startup(&thread_pid_board);
		
		rt_thread_init(&thread_send_temp_msta,
                   "temp-msta-task",
                   send_temp_msta_entry,
                   RT_NULL,
                   &thread_send_temp_msta_stack[0],
                   sizeof(thread_send_temp_msta_stack),8,10);
    rt_thread_startup(&thread_send_temp_msta);
}


void show_to_slave_info(void)
{
		to_slave_info = 1;
}
MSH_CMD_EXPORT(show_to_slave_info,show_to_slave_info);

void hide_to_slave_info(void)
{
		to_slave_info = 0;
}
MSH_CMD_EXPORT(hide_to_slave_info,hide_to_slave_info);
