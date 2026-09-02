#include <rtthread.h>
#include <rtdevice.h>
#include "public.h"
#include "LRC.h"
#include "IR-SF6.h"
#include "IR_app.h"
 
extern IR_Handler_t      IR1_handler;
#ifdef IR2_ENABLE
extern IR_Handler_t      IR2_handler;
#endif
 
uint8_t SHOW_SEND_CMD = 0;

/*命令超时处理---弃用*/
void ir_time_out_process(struct IR_tag* obj,uint8_t* MSG,uint16_t time_out)
{
	  uint8_t filter_cnt = 0;
	  uint16_t cnt = 0;
		while(1)
		{
				if(obj->echo_flag!=RT_FALSE)
				{
					  obj->is_IR_exist = 1; 
					  cnt = 0;
					  filter_cnt= 0;
						break;
				}
        rt_thread_mdelay(1); 
				cnt++;
				if(cnt>time_out)
				{
						cnt = 0;
						filter_cnt++; 
						break;
				}
		}
		if(filter_cnt>5)
		{
				filter_cnt= 0;
				obj->is_IR_exist = 0; 
				rt_kprintf("%s is no response!\n",MSG);
		}
}


/*满量程气体读数命令*/
void span_gas_reading(struct IR_tag* obj)
{
	   char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(obj,REG_ADD_SPAN_GAS_READING,IR_REG_READ_CMD,0,cmd); 
	   if( SHOW_SEND_CMD)
		 {
	      rt_kprintf("span_gas_reading cmd: %s \n ",cmd);
		 }
  	 obj->ir_send(cmd,rt_strlen(cmd));
} 

/*写满量程校准命令生成函数*/
void span_gas_calibrating_confirm(struct IR_tag * ir_obj,char *val)
{
		 char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,REG_ADD_SPAN_GAS_READING,IR_REG_WIRTE_CMD,val,cmd); 
	   if( SHOW_SEND_CMD)
	   rt_kprintf("span confirm write cmd:%s\n",cmd);
	   ir_obj->ir_send(cmd,rt_strlen(cmd));
	   
}


/*读出厂零点值命令生成函数*/
void fac_zero_point_read(struct IR_tag * ir_obj,char *val)
{
		 char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,FACTORY_DEFAULT_ZERO_SETTING,IR_REG_WIRTE_CMD,val,cmd); 
	   if( SHOW_SEND_CMD)
		 {
	      rt_kprintf("fac_zero_point_read cmd:%s\n",cmd);
		 }
	   ir_obj->ir_send(cmd,rt_strlen(cmd));
	   
}

/*零点复位到出厂*/
void Zero_point_reset(struct IR_tag * ir_obj,char *val)
{
		 char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,REG_ADD_IR_4TAGNUE,IR_REG_WIRTE_CMD,val,cmd); 
  	 
	   if( SHOW_SEND_CMD)
		 {
	      rt_kprintf("Zero_point_reset cmd:%s\n",cmd);
		 }
	   ir_obj->ir_send(cmd,rt_strlen(cmd)); 
}

/*满量程复位到出厂*/
void Span_point_reset(struct IR_tag * ir_obj,char *val)
{
		 char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,REG_ADD_SPAN_GAS_READING,IR_REG_WIRTE_CMD,val,cmd); 
  	 
	   if( SHOW_SEND_CMD)
		 {
	     rt_kprintf("Span_point_reset cmd:%s\n",cmd);
		 }
	   ir_obj->ir_send(cmd,rt_strlen(cmd)); 
}

/*读出厂满量程值命令生成函数*/
void fac_span_point_read(struct IR_tag * ir_obj,char *val)
{
		 char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,FACTORY_DEFAULT_SPAN_SETTING,IR_REG_READ_CMD,val,cmd); 
	   if( SHOW_SEND_CMD)
		 {
				rt_kprintf("fac_span_point_read cmd:%s\n",cmd);
		 }
		 ir_obj->ir_send(cmd,rt_strlen(cmd));
}


//获取气体浓度
void get_gas_concentration(struct IR_tag * ir_obj)
{
		 char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,REG_ADD_CONCENTRATION,IR_REG_READ_CMD,0,cmd); 
	   if( SHOW_SEND_CMD)
		 {
	      rt_kprintf("get_gas_concentration cmd:%s\n",cmd);
		 }
	   ir_obj->ir_send(cmd,rt_strlen(cmd)); 
}

/*零点强度度数命令*/
void zero_gas_strength_reading(struct IR_tag *ir_obj)
{
	   char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,REG_ADD_IR_4TAGNUE,IR_REG_READ_CMD,0,cmd); 
	   if( SHOW_SEND_CMD)
		 {
					rt_kprintf("zero_gas_strength_reading cmd:%s\n",cmd);
		 }
	   ir_obj->ir_send(cmd,rt_strlen(cmd)); 
}


/*写零点命令确认函数*/
void zero_point_calibrating_confirm(struct IR_tag * ir_obj,char *val)
{
		 char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,REG_ADD_IR_4TAGNUE,IR_REG_WIRTE_CMD,val,cmd); 
	   
	   if( SHOW_SEND_CMD)
		 {
	      rt_kprintf("zero_point_calibrating_confirm cmd-> %s\n",cmd);
		 }
		 ir_obj->ir_send(cmd,rt_strlen(cmd)); 
}


//获取传感器校正系数
void get_sensor_fraction_unit(struct IR_tag * ir_obj)
{
	   char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,REG_ADD_FACTOR_UNIT,IR_REG_READ_CMD,0,cmd); 
		 
	   if( SHOW_SEND_CMD)
		 {
	      rt_kprintf("get_sensor_fraction_unit cmd:%s\n",cmd);
		 }
	   ir_obj->ir_send(cmd,rt_strlen(cmd));    
}

//获取sensorID
void get_sensor_id(struct IR_tag * ir_obj)
{
     char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,REG_ADD_DEVICE_UNIQUE_NO,IR_REG_READ_CMD,0,cmd); 
		 
	   if( SHOW_SEND_CMD)
		 {
	      rt_kprintf("get_sensor_id cmd:%s\n",cmd);
		 }
	   ir_obj->ir_send(cmd,rt_strlen(cmd));  	 
}

//获取sensor软件版本
void get_sensor_sofeware_version(struct IR_tag * ir_obj)
{
		 char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,REG_ADD_SOFTWARE_VER,IR_REG_READ_CMD,0,cmd); 
		 
	   if( SHOW_SEND_CMD)
		 {
			 rt_kprintf("get_sensor_sofeware_version cmd:%s\n",cmd);
	   }
		 ir_obj->ir_send(cmd,rt_strlen(cmd));
}


//获取sensor类型
void get_sensor_type(struct IR_tag * ir_obj)
{
		 char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,REG_ADD_DEVICE_TYPE,IR_REG_READ_CMD,0,cmd); 
		 
	   if( SHOW_SEND_CMD)
		 {
	      rt_kprintf("get_sensor_type cmd:%s\n",cmd);
		 }
	   ir_obj->ir_send(cmd,rt_strlen(cmd));
}





//获取模块温度
void get_module_temp(struct IR_tag * ir_obj)
{
		 char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,REG_ADD_TMODULE,IR_REG_READ_CMD,0,cmd); 
	   if( SHOW_SEND_CMD)
		 {
	     rt_kprintf("get_module_temp cmd:%s\n",cmd);
		 }
	   ir_obj->ir_send(cmd,rt_strlen(cmd));
}


//获取sensor地址
void get_modbus_addr(struct IR_tag * ir_obj,uint8_t*add)
{
	   if(ir_obj && add)
		 {
				add[0] = ir_obj->device_add[0];
			  add[1] = ir_obj->device_add[1];
		 }
}


//获取sensor状态
void get_sensor_status(struct IR_tag * ir_obj)
{
		 char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,REG_ADD_STATUSFLAG,IR_REG_READ_CMD,0,cmd);

	   if( SHOW_SEND_CMD)
		 {
				rt_kprintf("get_sensor_status cmd:%s\n",cmd);
	   }
		 ir_obj->ir_send(cmd,rt_strlen((char*)cmd));
}


/*50PPM PLUS传感器恢复出厂*/
/*50ppm PLUS传感器恢复出厂
smartGAS FlowEVO-plus and smartGAS FlowEVO-plus cased 具有工厂备份功能
如果发生任何错误或错误设置，请恢复出厂设置。
步骤 1：写入用户密码 1234(0x04D2），到寄存器 0x000F（模式[0][1][2]）或 0xA00F（模式[12][23]）。
步骤 2：将控制数据 7（0x0007）写入至寄存器 0x0011（模式[0][1][2]）或 0xA011（模式[12][23]）。
然后，设备输出字符串“start recovery…” 同时，开始回复出厂设置，如果恢复正常，设备将自动重新启动。

注意:
恢复出厂设置期间不要关闭产品电源！
当恢复出厂设置开始时，请不要发送其他命令！
*/
void factory_reset_50_plus(struct IR_tag * ir_obj,char *val)
{
	   uint8_t len =0;
		 char cmd[50];
	   char passwd[] = "04D2";
	   char control_data[] = "0007";
	   rt_memset(cmd,0,50);
     generate_ir_cmd(ir_obj,REG_USER_PASSWORD,IR_REG_WIRTE_CMD,passwd,cmd);
	   if( SHOW_SEND_CMD)
		 {
	     rt_kprintf("REG_USER_PASSWORD cmd:%s\n",cmd);
		 }
	   ir_obj->ir_send(cmd,rt_strlen(cmd)+1);
		 len = ir_receive(get_ir1_handler(),get_ir1_handler()->response_data,RESPONSE_DATA_BUFFER_SIZE,1,50);  //timeout 参数的值不要大于1，否则影响正常接收
	   rt_kprintf("%s\n",get_ir1_handler()->response_data);
		 
		 rt_memset(cmd,0,50);
     generate_ir_cmd(ir_obj,REG_CONTROL_DATA,IR_REG_WIRTE_CMD,control_data,cmd);
	   if( SHOW_SEND_CMD)
		 {
	      rt_kprintf("REG_CONTROL_DATA cmd:%s\n",cmd);
		 }
	   ir_obj->ir_send(cmd,rt_strlen(cmd)+1);
		 len = ir_receive( get_ir1_handler(),get_ir1_handler()->response_data,RESPONSE_DATA_BUFFER_SIZE,1,50);  //timeout 参数的值不要大于1，否则影响正常接收
	   rt_kprintf("%s\n",get_ir1_handler()->response_data);
		 
}

/*读取预热状态*/
void get_preheat_status(struct IR_tag * ir_obj,char *val)
{
		 char cmd[20];
	   rt_memset(cmd,0,20);
     generate_ir_cmd(ir_obj,REG_PREHEAT_STA,IR_REG_READ_CMD,val,cmd); 

	   if( SHOW_SEND_CMD)
		 {
	      rt_kprintf("get_preheat_status cmd:%s\n",cmd);
		 }
	   ir_obj->ir_send(cmd,rt_strlen(cmd)); 
}

//获取sensor一系列信息
void get_device_info(struct IR_tag * ir_obj)
{
	    rt_memset(ir_obj->response_data,'\0',RESPONSE_DATA_BUFFER_SIZE);	
			rt_kprintf("********Get_sensor_fraction_unit********\n");
			get_sensor_fraction_unit(ir_obj);
      rt_thread_mdelay(100);
	    
			rt_kprintf("********Get_sensor_id********\n");
			get_sensor_id(ir_obj);
	    rt_thread_mdelay(100);
	    
			rt_kprintf("********Get_sensor_sofeware_version********\n");		 
			get_sensor_sofeware_version(ir_obj);
      rt_thread_mdelay(100);
	
			rt_kprintf("********Get_sensor_type********\n");		
			get_sensor_type(ir_obj);
      rt_thread_mdelay(100);
}


void show_ir_cmd(void)
{
		SHOW_SEND_CMD = 1;
}
MSH_CMD_EXPORT(show_ir_cmd,show _ir_cmd to console);

void close_ir_cmd(void)
{
		SHOW_SEND_CMD = 0;
}
MSH_CMD_EXPORT(close_ir_cmd,do_not_show _ir_cmd to console);


void reset_gas_con(void)
{
		 get_ir1_handler()->ir_send(":0706F001005097",rt_strlen(":0706F001005097"));
}
MSH_CMD_EXPORT(reset_gas_con,reset_gas_con );
