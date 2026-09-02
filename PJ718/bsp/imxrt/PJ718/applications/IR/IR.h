#ifndef _IR_H
#define _IR_H
#include "sys.h"
#include "IR.h"
/*命令数据域偏移量*/
#define RESPONSE_DATA_START_OFFSET     1            /*响应数据起始数据偏移量*/
#define LRC_OFFSET                     5            /*LRC位置偏移量*/

/*响应数据缓存区大小宏定义*/
#define RESPONSE_DATA_BUFFER_SIZE      64           

/*响应数据数据域偏移量宏定义*/
#define  NUM_OF_BYTE_OFFSET            4             /*字节数偏移量*/          
#define  CMD_OFFSET                    3             /*命令数偏移量*/    
#define  REAL_DATA_START_OFFSET        6             /*实际数据起始偏移量*/
#define  GAS_CONCETRATION_OFFSET       6             /*气体浓度值起始偏移量*/ 
#define  SOFTWARE_VERSION_OFFSET       6             /*软件版本值起始偏移量*/ 
#define  DEVICE_UNIQUE_ID_OFFSET       6             /*传感器内部唯一ID值起始偏移量*/
#define  DEVICE_TYPE_START_OFFSET      6             /*传感器类型值起始偏移量*/
#define  FRACTION_UNIT_OFFSET          6             /*系数及单位数据起始偏移量*/
#define  INTERNAL_ID_OFFSET            6             /*SN编码数据起始偏移量*/
#define  ZERO_GAS_READING_OFFSET       6             /*零点读数数据起始偏移量*/
#define  SPAN_GAS_READING_OFFSET       6             /*满量程读数数据起始偏移量*/
#define  MODULE_TEMP_OFFSET            6             /*温度读数偏移量*/

/*传感器各功能寄存器地址宏定义*/

#define  REG_ADD_MODBUS                0x00C0         /*读写modbus寄存器地址*/
#define  REG_ADD_DEVICE_TYPE           0x0080         /*传感器寄存器型号寄存器地址*/
#define  REG_ADD_SOFTWARE_VER          0x0084         /*软件版本寄存器地址*/
#define  REG_ADD_DEVICE_UNIQUE_NO      0x0086         /*传感器唯一序列号寄存器地址*/
#define  REG_ADD_MOD                   0x0005         /*给出气体浓度设定的值--只读*/
#define  REG_ADD_CONCENTRATION         0x000A         /*气体浓度读取寄存器*/
#define  REG_ADD_TMODULE               0x0003         /*传感器内部温度寄存器地址，作为温度校准的参考值*/
#define  REG_ADD_ALARM_LEVEL           0x0045         /*气体主报警值限值寄存器地址，可由用户设置*/
#define  REG_ADD_WARN_LEVEL            0x0044         /*气体预报警值限值寄存器地址，可由用户设置*/ 
#define  REG_ADD_IR_4TAGNUE            0x0047         /*零点参考值(IR_4tagnew)---寄存器存储零点时检测到的强度值寄存器地址*/ 
#define  REG_ADD_STATUSFLAG            0x0009         /*传感器状态信息寄存器地址*/ 
#define  REG_ADD_SPAN                  0x0054         /*量程参考值 -读写-软件版本5.30及更高版本：值必须在5000到15000之间。否则将重置为10000（默认值）*/ 
#define  REG_ADD_FACTOR_UNIT           0x004F         /*单位及系数列表寄存器地址 -给出气体单位的设置值-只读*/ 
#define  REG_ADD_ZERO_GAS_READING      0x0004         /*零点校准气体读数*/
#define  REG_ADD_SPAN_GAS_READING      0x0054         /*“量程”寄存器--此寄存器包含一个用于评估内部测量浓度的校正值*/
#define  FACTORY_DEFAULT_ZERO_SETTING  0x0059         /*出厂零点校准值---通过读取该值并将其写入IR_4tagnew ，可将smartGAS FLOWEVO零点重置为出厂默认(软件版本5.30及更高版本)*/
#define  FACTORY_DEFAULT_SPAN_SETTING  0x005A         /*工厂量程校准值 --通过读取该值并写入寄存器0x0054，可将smartGAS FLOWEVO 量程点重置为出厂默认值*/



/*Modbus 命令宏定义*/
#define  IR_REG_READ_CMD               0x03           /*读寄存器命令*/
#define  IR_REG_WIRTE_CMD              0x06           /*写寄存器命令*/



/*命令类型枚举*/
typedef enum cmd_type
{
	  NO_NE = 0,
	  MODBUS_ADD_RW,
	  DEVICE_TYPE_R,
	  SOFTWARE_VER_R,
	  DEVICE_UNIQUE_NO_R,
	  MOD_R,
	  CONCENTRATION_R,
	  T_MODULE_R,
	  ALARM_LEVEL_RW,
	  WARN_LEVEL_RW,
	  IR_4TAGNUE_R,
	  IR_4TAGNUE_W,
	  STATUSFLAG_R,
	  REG_ADD_FRACTION_R, 
	  AUTO_DEVICE_ADD_CHECK,
	  REG_ADD_SPAN_GAS_READING_R,
	  REG_ADD_ZERO_GAS_READING_R,
	  REG_ADD_SPAN_GAS_READING_W
}cmd_type_t;


typedef enum error_tag
{
		E_OK = 0,
	  E_LRC_ERROR,
	  E_ADD_ERROR,
}error_type_t;

/*命令<-->函数结构体---根据命令类型执行响应的回调函数(用于处理响应数据)*/
typedef struct func_on_cmd
{
		cmd_type_t cmd_type;
	  void (*ops_on_cmd)(void *);
}ops_on_cmd_t;


typedef struct device_val
{
	  rt_bool_t is_out_of_range;
	  char modbus_add[2];
	  char device_type[8];
	  char software_version[5]; 
    char unique_device_num[12];
	  char mod_val[5];
	  char gas_concentration[8];
	  char zero_gas_reading[5];
	  char span_gas_reading[5];
	  char T_Modual_val[5];
	  char Alarm_level[5];
	  char Warn_Level[5];
	  char IR_4tague[5];
	  char status[2]; 
		char fraction_unit_ch[15];
		char module_temp[4];
	  uint16_t gas_concentration_dec;
	  uint16_t span_reading_dec;
		float fraction_unit;
		float compensated_span_gas_reading;
		float module_Temp;
		float compensated_gas_concentration;
		float gas_concentration_float;
		float compensated_zero_gas_reading;
}read_device_val_t;


/*红外设备结构体*/
typedef struct IR_tag
{
	  rt_bool_t geting_data_Status;
	  uint16_t time_out; 
	  error_type_t err_type;
	  rt_bool_t echo_flag;
	  rt_bool_t is_IR_exist;
	  rt_bool_t auto_device_find_flag;
	  rt_bool_t flag_sw;
    read_device_val_t obtained_val;  
		cmd_type_t cmd_type;
	  rt_timer_t IR_timeout_timer;
	  uint8_t num_of_response_byte;
	  char cal_lrc[2];
	  rt_mutex_t IR_send_lock;   
	  rt_sem_t ir_data_proc_sem;
	  rt_sem_t zero_cal_notify_sem;
    rt_sem_t span_cal_notify_sem;
	  char device_add[2];
	  char send_ir_cmd[18];
	  char response_data[RESPONSE_DATA_BUFFER_SIZE];
	  void (*get_lrc)( char *, uint8_t, char *);
	  rt_bool_t (*is_lrc_right)(const char * ,const char * );
	  rt_bool_t (*is_add_right)(const char * ,const char * );
}IR_Handler_t;


/*命令自动生成函数*/
void Generate_IR_Commad(struct IR_tag * ir_obj,uint16_t REG_ADD,uint8_t cmd_type,char*write_data,char *cmd_str);
void IR_Send_Command(struct IR_tag * ir_obj,char *cmd);
#endif
