#ifndef _IR_SF6_H
#define _IR_SF6_H
#include <rtthread.h>
#include "moving_average.h"

/* IR2 (1000ppm) 传感器使能宏开关，注释掉即关闭 */
#define IR2_ENABLE

#define IR1_ENABLE
/*命令数据域偏移量*/
#define RESPONSE_DATA_START_OFFSET     0            /*响应数据起始数据偏移量*/
#define LRC_OFFSET                     5            /*LRC位置偏移量*/

/*响应数据缓存区大小宏定义*/
#define RESPONSE_DATA_BUFFER_SIZE      512           

/*响应数据数据域偏移量宏定义*/
#define  NUM_OF_BYTE_OFFSET            4              /*字节数偏移量*/          
#define  CMD_OFFSET                    3              /*命令数偏移量*/    
#define  REAL_DATA_START_OFFSET        6              /*实际数据起始偏移量*/
#define  GAS_CONCETRATION_OFFSET       6              /*气体浓度值起始偏移量*/ 
#define  SOFTWARE_VERSION_OFFSET       6              /*软件版本值起始偏移量*/ 
#define  DEVICE_UNIQUE_ID_OFFSET       6              /*传感器内部唯一ID值起始偏移量*/
#define  DEVICE_TYPE_START_OFFSET      6              /*传感器类型值起始偏移量*/
#define  FRACTION_UNIT_OFFSET          6              /*系数及单位数据起始偏移量*/
#define  INTERNAL_ID_OFFSET            6              /*SN编码数据起始偏移量*/
#define  ZERO_GAS_READING_OFFSET       6              /*零点读数数据起始偏移量*/
#define  SPAN_GAS_READING_OFFSET       6              /*满量程读数数据起始偏移量*/
#define  MODULE_TEMP_OFFSET            6              /*温度读数偏移量*/
#define  FAC_ZERO_POINT_OFFSET         6              /*出厂零点读数偏移量*/
#define  FAC_SPAN_POINT_OFFSET         6              /*出厂满量程读数偏移量*/

/*传感器各功能寄存器地址宏定义*/
#define  REG_ADD_MODBUS                0x00C0         /*读写modbus寄存器地址*/
#define  REG_ADD_DEVICE_TYPE           0x0080         /*传感器寄存器型号寄存器地址*/
#define  REG_ADD_SOFTWARE_VER          0x0084         /*软件版本寄存器地址*/
#define  REG_ADD_DEVICE_UNIQUE_NO      0x0086         /*传感器唯一序列号寄存器地址*/
#define  REG_ADD_MOD                   0x0005         /*给出气体浓度设定的值--只读*/
#define  REG_ADD_CONCENTRATION         0x000A         /*气体浓度读取寄存器*/
#define  REG_ADD_TMODULE               0x0003         /*传感器内部温度寄存器地址，作为温度校准的参考值*/
//#define  REG_ADD_ALARM_LEVEL         0x0045         /*气体主报警值限值寄存器地址，可由用户设置*/
//#define  REG_ADD_WARN_LEVEL          0x0044         /*气体预报警值限值寄存器地址，可由用户设置*/ 
#define  REG_ADD_IR_4TAGNUE            0x0047         /*零点参考值(IR_4tagnew)---寄存器存储零点时检测到的强度值寄存器地址*/ 
#define  REG_ADD_STATUSFLAG            0x0009         /*传感器状态信息寄存器地址*/ 
#define  REG_ADD_SPAN                  0x0054         /*量程参考值 -读写-软件版本5.30及更高版本：值必须在5000到15000之间。否则将重置为10000（默认值）*/ 
#define  REG_ADD_FACTOR_UNIT           0x004F         /*单位及系数列表寄存器地址 -给出气体单位的设置值-只读*/ 
#define  REG_ADD_PWM_PERIOD            0x0064         /* PWM half period, 2ms/tick, Hz = 250/tick */
#define  REG_ADD_CONC_FILTER           0x0065         /*浓度输出模式：0原始，1滤波*/
#define  REG_ADD_LOCKIN                0x0066         /*锁相周期：1~6*/
#define  REG_ADD_CONC_MODEL            0x006A         /*0反演 1多项式 2双反演分段 3低多项高反演*/
#define  REG_ADD_FIT_GAIN              0x0073         /*多项式满量程增益(尺子)，10000=1*/
#define  REG_ADD_SEG_ACTIVE            0x0103         /*分段活动段：0低 1高*/
#define  REG_ADD_SEG_GAIN_LO           0x0104
#define  REG_ADD_SEG_GAIN_HI           0x0105
#define  REG_ADD_FIT_T0                0x0074         /*基准校准温度 T0：℃×100，默认 2500=25℃*/
#define  REG_ADD_ZERO_BIAS             0x0075         /*零偏 d：有符号，ppm×100*/
#define  REG_ADD_ZERO_BIAS_CAL         0x0076         /*读触发零偏校准（不改 R0）*/
#define  REG_ADD_FAC_RESET_PROBE       0x0077         /*写1恢复探头出厂*/
#define  REG_ADD_ZERO_GAS_READING      0x0004         /*零点校准气体读数*/
#define  REG_ADD_SPAN_GAS_READING      0x0054         /*“量程”寄存器--此寄存器包含一个用于评估内部测量浓度的校正值*/
#define  FACTORY_DEFAULT_ZERO_SETTING  0x0059         /*出厂零点校准值---通过读取该值并将其写入IR_4tagnew ，可将smartGAS FLOWEVO零点重置为出厂默认(软件版本5.30及更高版本)*/
#define  FACTORY_DEFAULT_SPAN_SETTING  0x005A         /*工厂量程校准值 --通过读取该值并写入寄存器0x0054，可将smartGAS FLOWEVO 量程点重置为出厂默认值*/
#define  REG_USER_PASSWORD             0xA00F         /*50PPM 传感器恢复出厂设置时：步骤1 写入用户密码 1234(0x04D2）到此寄存器*/
#define  REG_CONTROL_DATA              0xA011         /*50PPM 传感器恢复出厂设置时：步骤2：将控制数据 7（0x0007）写入到此寄存器*/
#define  REG_PREHEAT_STA               0xA042         /*预热状态*/

/*Modbus 命令宏定义*/
#define  IR_REG_READ_CMD               0x03           /*读寄存器命令*/
#define  IR_REG_WIRTE_CMD              0x06           /*写寄存器命令*/


#define NUM_OF_RAW_SENSOR_DATA         4
//#define NUM_OF_RAW_SENSOR_DATA_7       7
//#define NUM_OF_MIDIAN_FILTERING        8
//#define NUM_OF_MIDIAN_FILTERING_7      7

// ==================== 中值滤波配置 ====================
#define MAX_MEDIAN_FILTER_SIZE  15   // 最大支持 15 点滤波

/* 每传感器滤波/快速跟随状态（对齐 20260622） */
typedef struct
{
    uint8_t FirstInit;   /* 1=一阶未初始化 */
    float   Filt1st;     /* 一阶低通输出 */
    float   LastRaw;     /* 去重用上一原始值 */
    uint8_t StableStd;   /* 1=滤波态 0=快速跟随 */
    uint8_t StablePrec;  /* 1=滤波态 0=快速跟随 */
    uint8_t CntStd;      /* 快跟时连续 |diff|<=Thr 计数 */
    uint8_t CntPrec;     /* 快跟时连续 |diff|<=Thr 计数 */
    float   MedOut;      /* 中值结果（一阶/卡尔曼输入） */
} t_ir_filt_t;


/* 变量定义 */
typedef enum
{
	  GET_GAS_CON = 0,
	  GET_SENSOR_STA,
	  GET_MODULE_TEMP,
	  GET_FRACTION_UNIT,
	  GET_SENSOR_ID,
	  GET_SENSOR_VER,
	  GET_SENSOR_TYPE,
	  SPAN_GAS_READING,
	  ZERO_GAS_READING,
	  ZERO_GAS_STRENGTH_READING,
	  ZERO_CAL_CONFIRM,
	  SPAN_CAL_CONFIRM,
	  FAC_ZERO_READ,
	  FAC_SPAN_READ,
	  ZERO_POINT_RESET,
	  SPAN_POINT_RESET,
	  RESET_TO_FACTORY,
	  PREHEAT_STAT,
}ir_cmd_t;

typedef enum 
{
		MAIN_PAGE=0,
		CAL_PAGE,
		ZERO_CAL_CONF,
		SPAN_CAL_CONF,
	  GET_INFO,
	  ZERO_POINT_RESET_TO_FAC,
	  SPAN_POINT_RESET_TO_FAC,
	  IDLE_STA,
	  GET_SENSOR_STATUS,
	  RESET_TO_FACTORY_50,
	  ZERO_BIAS_CAL,           /* 读 0076 触发零偏校准 */
}opt_t;

typedef enum
{
		_50_PPM=0,
    _1000_PPM,  
}range_type_t;

typedef struct ops
{
	 rt_bool_t measure_sta;
	 rt_bool_t sta_50ppm;
	 rt_bool_t sta_1000ppm;
	 char user_data[8];
	 char peak_buff[8];
	 double temp_ppm;
	 double peak_ppm;
	 double temp_gm;
	 double peak_gm; 
	 double temp_cc;
	 double peak_cc; 
	 range_type_t range_type;
	 opt_t ops;
	 rt_mutex_t ops_status_mutex;
}ir_ops_t;


typedef struct m_val{
	char ppm_peak[10];
	char ppm_gas_con[10];
	char ppm_compenstated_peak[10];
	char ppm_compensated_gas_con[10];
	double gas_con_ppm;
	
	char gm_peak[10];
	char gm_gas_con[10];
	char gm_compenstated_peak[10];
	char gm_compensated_gas_con[10];
	double gas_con_gm;
	
	char cc_peak[10];
	char cc_gas_con[10];
	char cc_compenstated_peak[10];
	char cc_compensated_gas_con[10];
	double gas_con_cc;
	
	char Peak[10];
	char Gas_con[10];
	
  char Unit[10];
	uint16_t rang;
	double con_res;
	double con_res_2;	//20260605yyt
	double peak_reading;
	double m_bg_gas;
	rt_bool_t bgas_sta;
}mval_t;

/*IR命令类型枚举*/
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
	  IR_4TAGNUE_R,
	  IR_4TAGNUE_W,
	  STATUSFLAG_R,
	  REG_ADD_FRACTION_R, 
	  AUTO_DEVICE_ADD_CHECK,
	  REG_ADD_SPAN_GAS_READING_R,
	  REG_ADD_SPAN_GAS_READING_W,
	  FACTORY_DEFAULT_ZERO_SETTING_R,
    FACTORY_DEFAULT_SPAN_SETTING_R,
	  REG_USER_PASSWORD_W,
		REG_CONTROL_DATA_W,
		REG_PREHEAT_STA_R,
}cmd_type_t;


typedef enum error_tag
{
		E_OK = 0,
	  E_LRC_ERROR,
	  E_ADD_ERROR,
}error_type_t;



//任务状态机
typedef struct ir_op
{
		opt_t cmd_type;
	  void(*func)(range_type_t range_t,char*user_data);
}ir_operation_t;



/*命令<-->函数结构体---根据命令类型执行响应的回调函数(用于处理响应数据)*/
typedef struct func_on_cmd
{
		cmd_type_t cmd_type;
	  void (*ops_on_cmd)(void *);
}ops_on_cmd_t;


/*红外数据结构体*/
typedef struct device_val
{
	  rt_bool_t warm_up_sta;
	  rt_bool_t start_up_sta;
	  rt_bool_t is_out_of_range;
	  rt_bool_t zero_cal_sta;
	  rt_bool_t zero_cal_flag;
	  rt_bool_t span_cal_sta;
	  rt_bool_t span_cal_flag;
	  rt_bool_t sensor_reset_to_fac_sta;
	  rt_bool_t sensor_reset_to_fac_flag;
	  uint8_t uint_fra;
	  uint8_t sensor_raw_data_array_index;
	  uint8_t median_filtered_data_array_index;
	  float sensor_raw_data;
	  //float sensor_raw_data_array[MAX_MEDIAN_FILTER_SIZE];
    //float median_filtered_data_array[MAX_MEDIAN_FILTER_SIZE];
	  float median_filtering_data;
	  float kalman_filtering_data;
	  float correted_raw_data;
      float zero_point_raw_data_array[30];
	  char modbus_add[2];
	  char device_type[9];
	  char mod_val[5];
	  char software_version[10];
     char unique_device_num[20];
	  char gas_concentration[20];
	  char gas_conc_ch[10];
	  char gas_con_hex[10];
	  char zero_gas_reading[10];
	  char span_gas_reading[10];
	  char span_gas_reading_dec[10];
	  char T_Modual_val[15];
	  char Alarm_level[5];
	  char Warn_Level[5];
	  char IR_4tague[5];
	  char fac_zero_point[4];
	  char fac_span_point[4];
	  char status[2]; 
		char fraction_unit_ch[15];
		/* Four ASCII hex digits plus a terminator for strtol(). */
		char module_temp[5];
		char preheat_sta[4];
		float fraction_unit;
		float compensated_span_gas_reading;
		float module_Temp;
		float compensated_gas_concentration;
		float gas_concentration_float;
		float compensated_zero_gas_reading;
		int32_t gas_concentration_dec; /* 0x000A hex→dec，需容纳 0~65535 */
	  int32_t span_reading_dec;
		float sensor_raw_data_array[MAX_MEDIAN_FILTER_SIZE];
    float median_filtered_data_array[MAX_MEDIAN_FILTER_SIZE];
}read_device_val_t;


/*红外设备结构体*/
typedef struct IR_tag
{
	  rt_bool_t geting_data_Status;
	  error_type_t err_type;
	  rt_bool_t echo_flag;
	  rt_bool_t is_IR_exist;
	  rt_bool_t auto_device_find_flag;
	  rt_bool_t flag_sw;
    read_device_val_t obtained_val;  
		cmd_type_t cmd_type;
	  rt_timer_t IR_timeout_timer;
	  rt_device_t serial_ir;
	  rt_sem_t rx_sem;
	  uint8_t index;
	  uint8_t minus_less_cnt;
	  uint8_t num_of_response_byte;
	  uint8_t offline_cnt;
	  uint16_t time_out; 
	  uint16_t sensor_type;
	  uint16_t range;
	  float gas_reading_array[10];
	  float temp_reading;
	  float compare_reading;
	  char dev_name[10];
	  char send_ir_cmd[18];
	  char cal_lrc[2];
	  char device_add[2];
	  char response_data[RESPONSE_DATA_BUFFER_SIZE];
	  char response_raw_data[RESPONSE_DATA_BUFFER_SIZE];
	  int (*ir_send)(char *buf, int len);
	  void (*get_lrc)( char *, uint8_t, char *);
		rt_err_t (*ir_uart_input)(rt_device_t dev, rt_size_t size);
	  rt_bool_t (*is_lrc_right)(const char * ,const char * );
	  rt_bool_t (*is_add_right)(const char * ,const char * );
		uint16_t valid_sample_count;          /* 有效样本数（最大 MAX_MEDIAN_FILTER_SIZE） */
    float temp_filter_buf[MAX_MEDIAN_FILTER_SIZE];
		t_ir_filt_t Filt;                     /* 一阶/快速跟随状态 */
}IR_Handler_t;


extern MovingAverage moving_average_reading_ppm_data1;
extern MovingAverage moving_average_reading_ppm_data2;
void set_reset_fac_sta(IR_Handler_t* obj,rt_bool_t sta);
void set_modbus_addr(struct IR_tag * ir_obj,uint8_t* addr);
void reset_peak_reading(uint8_t unit);
mval_t* get_auto_gas_reading(rt_bool_t compensated_flag,uint8_t unit);
char* get_sf6_unit(void);
float get_fra_unit(IR_Handler_t* obj);
float ir2_conc_scale_active(void);
char* Get_sensor_fac_zero_val(IR_Handler_t* obj);
char* Get_sensor_fac_span_val(IR_Handler_t* obj);
char* Get_sensor_temperature(IR_Handler_t* obj);
rt_bool_t Get_zero_cal_sta(IR_Handler_t* obj);
rt_bool_t Get_span_cal_sta(IR_Handler_t* obj);
void Set_zero_cal_sta(IR_Handler_t* obj,rt_bool_t sta);
void Set_span_cal_sta(IR_Handler_t* obj,rt_bool_t sta);
char* Get_span_ref_hex(IR_Handler_t* obj);
char* Get_span_ref_dec(IR_Handler_t* obj);
char* Get_gas_con(IR_Handler_t* obj,uint8_t if_compensated);
char* Get_zero_strenght(IR_Handler_t* obj);
char* Get_sensor_fra_unit(IR_Handler_t* obj);
char* Get_sensor_ver(IR_Handler_t* obj);
char* Get_sensor_ID(IR_Handler_t* obj);
char* Get_sensor_type(IR_Handler_t* obj);
rt_bool_t get_ir50ppm_warm_up_sta(void);
rt_bool_t get_ir1000ppm_warm_up_sta(void);
rt_bool_t get_ir50ppm_startup_sta(void);
rt_bool_t get_ir1000ppm_startup_sta(void);
rt_bool_t get_reset_fac_sta(IR_Handler_t* obj);
void set_ir_measure_sta(rt_bool_t sta);
char* get_peak(void);
rt_bool_t is_50ppm_sensor_exist(void);
rt_bool_t is_1000ppm_sensor_exist(void);
rt_bool_t get_sta_50ppm(void);
rt_bool_t get_sta_1000ppm(void);
void set_reset_fac_flag(IR_Handler_t* obj,rt_bool_t flag);
rt_bool_t get_reset_fac_flag(IR_Handler_t* obj);
char* get_compensated_gas_con(uint8_t val);
char*get_compensated_peak_val(void);
void set_ir_ops(opt_t val);
opt_t get_ir_ops(void);
void clear_peak(void);
char*get_user_data(void);
void set_user_data(char*data);
range_type_t get_range_type(void);
void set_range_type(range_type_t val);
range_type_t get_auto_range(void);
IR_Handler_t* get_ir1_handler(void);
IR_Handler_t* get_ir2_handler(void);
void response_data_process(cmd_type_t cmd_type,struct IR_tag * ir_obj);
void generate_ir_cmd(IR_Handler_t * ir_obj,uint16_t REG_ADD,uint8_t cmd_type,char*write_data,char *cmd_str);
void preheat_status_get(void *obj);
void get_preheat_status(struct IR_tag * ir_obj,char *val);
void IR_Send_Command(IR_Handler_t * ir_obj,uint8_t *cmd);
int32_t get_gas_con_dec(IR_Handler_t* obj);
int32_t get_span_ref_dec(IR_Handler_t* obj);
void Set_zero_cal_flag(IR_Handler_t* obj,rt_bool_t sta);
void set_auto_zero_from_main(uint8_t on);
uint8_t get_auto_zero_from_main(void);
void Set_span_cal_flag(IR_Handler_t* obj,rt_bool_t sta);
rt_bool_t Get_zero_cal_flag(IR_Handler_t* obj);
rt_bool_t Get_span_cal_flag(IR_Handler_t* obj);
char* get_gas_con_hex(IR_Handler_t*obj);
void get_set_ir_data(ir_cmd_t cmd,IR_Handler_t* ir_obj,char* user_data);
int ir_receive(IR_Handler_t* ir_obj,char *buf, int bufsz, int timeout, int bytes_timeout);
int ir_reg_read_u16(IR_Handler_t *ir_obj, uint16_t reg, uint16_t *value);
int ir_reg_write_u16(IR_Handler_t *ir_obj, uint16_t reg, uint16_t value);
int ir_reg_write_hold(IR_Handler_t *ir_obj, const uint16_t *addr, const uint16_t *want,
                      uint16_t *got, uint8_t n, uint8_t *fail_i);
int ir_probe_clear_zero_bias(IR_Handler_t *ir_obj);
int ir_probe_write_zero_bias(IR_Handler_t *ir_obj, int16_t d_x100);
int ir_probe_zero_bias_cal(IR_Handler_t *ir_obj);
int ir_probe_refresh_fit_t0(IR_Handler_t *ir_obj);
int16_t ir_probe_get_fit_t0_x100(void);
uint8_t ir_probe_fit_t0_valid(void);
int ir_probe_write_fit_t0(IR_Handler_t *ir_obj, int16_t t0_x100);
int ir_probe_sync_conc_model(IR_Handler_t *ir_obj);
int ir_probe_refresh_zero_bias(IR_Handler_t *ir_obj);
int16_t ir_probe_get_zero_bias_x100(void);
uint8_t ir_probe_zero_bias_valid(void);
uint8_t ir_probe_take_zero_bias_changed(void);
/* 当前模型对应的满量程寄存器：反演 0054，多项式 0073 */
uint16_t ir_probe_active_span_reg(void);
int ir_probe_refresh_span(IR_Handler_t *ir_obj);
int ir_probe_write_span(IR_Handler_t *ir_obj, uint16_t value);
void ir_probe_reset_span_reg(void);
void ir_mode_reg_request(uint8_t do_zero);
#endif
