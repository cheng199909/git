#include <rtthread.h>
#include <rtdevice.h>
#include "public.h"
#include <board.h>
#include "LRC.h"
#include "IR-SF6.h"
#include "IR_app.h"
#include <stdio.h>
#include <stdlib.h>
#include "filtering_algorithm.h"
#include "parameter.h"
#include "math.h"
// 声明外部传感器句柄（定义在 IR-SF6.c 中）
extern IR_Handler_t IR1_handler;
#ifdef IR2_ENABLE
extern IR_Handler_t IR2_handler;
#endif
extern IR_Handler_t* get_ir1_handler(void);
extern IR_Handler_t* get_ir2_handler(void);
/* ****************************线程堆栈，优先级，时间片宏定义***************/
#define THREAD_STACK_SIZE 512
#define THREAD_PRIORITY 1
#define THREAD_TIMESLICE 500

/*********************************全局变量*********************************/

////
// 用于 UI 额外显示的标准模式浓度值
char g_std_conc[16] = {0};   
char g_quick_conc[16] = {0}; // 保留快速模式值备用

/*
*函数名  ：generate_ir_cmd
*函数功能：通过寄存器功能寄存器器地址宏定义自动生成对应的发送命令，LRC校验自动添加
*参数    ：REG_ADD   :寄存器地址宏定义，见IR.h头文件
					 cmd_type  :读写操作命令，IR_REG_READ_CMD(0x03),IR_REG_WIRTE_CMD(0x06),宏定义见IR.h头文件
					 write_data:当cmd_type为IR_REG_WIRTE_CMD时，该参数填写对应参数十六进制字符串，如0x1F0B,则填“1F0B”,当cmd_type为IR_REG_READ_CMD时，该参数填写0即可
					 cmd_str   :生成的命令通过该参数返回
版本     : V1.0.0
时间     : 2021-2-21
*/
void generate_ir_cmd(struct IR_tag * ir_obj,uint16_t REG_ADD,uint8_t cmd_type,char*write_data,char *cmd_str)
{
	  ir_obj->echo_flag = RT_FALSE;	
		switch(REG_ADD)
	  {
			case REG_ADD_MODBUS:
				                 {
                           if(cmd_type==IR_REG_READ_CMD)
													 {
														 char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','0','C','0','0','0','0','1'};
                             ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
														 cmd[15] = '\r';
														 cmd[16] = '\n';
														 rt_strncpy((char*)cmd_str,(char*)cmd,17);
														 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);  
														 ir_obj->cmd_type = MODBUS_ADD_RW;	  
                             ir_obj->echo_flag = RT_FALSE;																 
													 }
													 else if(cmd_type==IR_REG_WIRTE_CMD)
													 {
															char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','6','0','0','C','0',write_data[0],write_data[1]};
                              ir_obj->get_lrc(cmd+1,10,cmd+11); //添加LRC校验码
														  cmd[13] = '\r';
														  cmd[14] = '\n';
														  rt_strncpy((char*)cmd_str,(char*)cmd,15);
															rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,15);
														  ir_obj->cmd_type = MODBUS_ADD_RW;		
                              ir_obj->echo_flag = RT_FALSE;																	
													 }
				                   break;
												 }
		  case REG_ADD_DEVICE_TYPE:
			                   {
													   char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','0','8','0','0','0','0','4'}; 
														 ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码 
														 cmd[15] = '\r';
														 cmd[16] = '\n';		
														 rt_strncpy((char*)cmd_str,(char*)cmd,17);
														 //rt_kprintf("device type cmd:%s\n",cmd);	  
                             rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);															 
														 ir_obj->cmd_type = DEVICE_TYPE_R;   
                             ir_obj->echo_flag = RT_FALSE;																 
				                     break;
												 }
			case REG_PREHEAT_STA:
												 {
													   char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','A','0','4','2','0','0','1'}; 
														 ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码 
														 cmd[15] = '\r';
														 cmd[16] = '\n';
														 rt_strncpy((char*)cmd_str,(char*)cmd,17);
														 //rt_kprintf("device type cmd:%s\n",cmd);	  
                             rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);															 
														 ir_obj->cmd_type = REG_PREHEAT_STA_R;   
                             ir_obj->echo_flag = RT_FALSE;						
														break;
												 }
			case REG_ADD_SOFTWARE_VER:
				                 {
													   char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','0','8','4','0','0','0','2'};
                             ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
														 cmd[15] = '\r';
														 cmd[16] = '\n';
														 rt_strncpy((char*)cmd_str,(char*)cmd,17); 
														 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);				 
														 ir_obj->cmd_type = SOFTWARE_VER_R;	 		
                             ir_obj->echo_flag = RT_FALSE;																 
				                   break;
												 }
									 
		  case REG_ADD_DEVICE_UNIQUE_NO:
				                 {
													   char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','0','8','6','0','0','0','4'};
                             ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
														 cmd[15] = '\r';
														 cmd[16] = '\n';
														 rt_strncpy((char*)cmd_str,(char*)cmd,17); 
														 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);
														 ir_obj->cmd_type = DEVICE_UNIQUE_NO_R;	 		
                             ir_obj->echo_flag = RT_FALSE;																
				                     break;
												 }
			case REG_ADD_MOD:
				                 {
													   char cmd[17] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','0','0','5','0','0','0','1'};
                             ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
														 cmd[15] = '\r';
														 cmd[16] = '\n';
														 rt_strncpy((char*)cmd_str,(char*)cmd,17); 
														 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);	 
														 ir_obj->cmd_type = MOD_R;	 	
                             ir_obj->echo_flag = RT_FALSE;																 
				                     break;
												 }
			case REG_ADD_CONCENTRATION:
				                 {
													   char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','0','0','A','0','0','0','1'};
                             ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
														 cmd[15] = '\r';
														 cmd[16] = '\n';
														 rt_strncpy((char*)cmd_str,(char*)cmd,17);
														 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);	
														 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);	 	  
														 ir_obj->cmd_type = CONCENTRATION_R;         
                             ir_obj->echo_flag = RT_FALSE;																 
				                     break;
												 }
		  case REG_ADD_TMODULE:
				                 {
													   char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','0','0','3','0','0','0','1'};
                             ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
														 cmd[15] = '\r';
														 cmd[16] = '\n';
														 rt_strncpy((char*)cmd_str,(char*)cmd,17); 
														 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);	 	 
														 ir_obj->cmd_type = T_MODULE_R;    
                             ir_obj->echo_flag = RT_FALSE;																 
				                     break;
												 }

			case REG_ADD_IR_4TAGNUE:
				                 {
													   //读
													   if(cmd_type==IR_REG_READ_CMD)
														 {
															 char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','0','4','7','0','0','0','1'};
															 ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
															 cmd[15] = '\r';
															 cmd[16] = '\n';
															 rt_strncpy((char*)cmd_str,(char*)cmd,17); 
															 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);	 				 
															 ir_obj->cmd_type = IR_4TAGNUE_R;	
                               ir_obj->echo_flag = RT_FALSE;																	 
															 break;
														 }
                             //写
				                     else if(cmd_type==IR_REG_WIRTE_CMD)
													   {
															 char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','6','0','0','4','7',write_data[0]&0x7f,write_data[1]&0x7f,write_data[2]&0x7f,write_data[3]&0x7f};
															 ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
															 cmd[15] = '\r';
															 cmd[16] = '\n';
															 rt_strncpy((char*)cmd_str,(char*)cmd,17); 
															 rt_kprintf("write cmd:%s\n",cmd); 
															 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);	 				 
															 ir_obj->cmd_type = IR_4TAGNUE_W;			
                               ir_obj->echo_flag = RT_FALSE;
															 ir_obj->obtained_val.zero_cal_sta = RT_FALSE;	 
															 break; 
														 } 
												 }
			case REG_ADD_STATUSFLAG:
				                 {
													   char cmd[17] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','0','0','9','0','0','0','1'};
                             ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
														 cmd[15] = '\r';
														 cmd[16] = '\n';
														 rt_strncpy((char*)cmd_str,(char*)cmd,17); 
                             rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);	 	
														 ir_obj->cmd_type = STATUSFLAG_R;			
                             ir_obj->echo_flag = RT_FALSE;																 
				                   break;
												 }
	    case REG_ADD_FACTOR_UNIT:  
			                   {
													   char cmd[17] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','0','4','F','0','0','0','1'};
                             ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
														 cmd[15] = '\r';
														 cmd[16] = '\n';
														 rt_strncpy((char*)cmd_str,(char*)cmd,17); 
                             rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);	 	
														 ir_obj->cmd_type = REG_ADD_FRACTION_R;	   
                             ir_obj->echo_flag = RT_FALSE;	 															 
				                     break;
												 }

			case REG_ADD_SPAN_GAS_READING:
			                   {
													   if(cmd_type==IR_REG_READ_CMD)
														 {
															 char cmd[17] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','0','5','4','0','0','0','1'};
															 ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
															 cmd[15] = '\r';
															 cmd[16] = '\n';
															 rt_strncpy((char*)cmd_str,(char*)cmd,17); 
															 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);	 	
															 ir_obj->cmd_type = REG_ADD_SPAN_GAS_READING_R;	
															 ir_obj->echo_flag = RT_FALSE;	  	  
															 break; 
													   }
														 if(cmd_type==IR_REG_WIRTE_CMD)
													   {
															 char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','6','0','0','5','4',write_data[0]&0x7f,write_data[1]&0x7f,write_data[2]&0x7f,write_data[3]&0x7f};
															 //char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','6','0','0','5','4','2','8','1','A'}; 	 
															 ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
															 cmd[15] = '\r';
															 cmd[16] = '\n';
															 rt_strncpy((char*)cmd_str,(char*)cmd,17); 		
                               rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);	
															 ir_obj->cmd_type = REG_ADD_SPAN_GAS_READING_W;	
															 ir_obj->echo_flag = RT_FALSE;		
                               ir_obj->obtained_val.span_cal_sta = RT_FALSE;	 															 
															 break; 
														 }	
				                   break;
												 }
					case FACTORY_DEFAULT_ZERO_SETTING:	
												 {
														 char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','0','5','9','0','0','0','1'};
														 ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
														 cmd[15] = '\r';
														 cmd[16] = '\n';
														 rt_strncpy((char*)cmd_str,(char*)cmd,17); 		
														 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);	 																 
														 ir_obj->cmd_type = FACTORY_DEFAULT_ZERO_SETTING_R;	
														 ir_obj->echo_flag = RT_FALSE;
														 break;
												 }
          case FACTORY_DEFAULT_SPAN_SETTING:	
												 {
													   char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','3','0','0','5','A','0','0','0','1'};
														 ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
														 cmd[15] = '\r';
														 cmd[16] = '\n';
														 rt_strncpy((char*)cmd_str,(char*)cmd,17); 		
														 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);	 																 
														 ir_obj->cmd_type = FACTORY_DEFAULT_SPAN_SETTING_R;	
														 ir_obj->echo_flag = RT_FALSE;					
														 break;
												 }
				  case REG_USER_PASSWORD:
												 {
														 char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','6','A','0','0','F',write_data[0]&0x7f,write_data[1]&0x7f,write_data[2]&0x7f,write_data[3]&0x7f};
														 ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
														 cmd[15] = '\r';
														 cmd[16] = '\n';
														 rt_strncpy((char*)cmd_str,(char*)cmd,17); 		
														 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);	 																 
														 ir_obj->cmd_type = NO_NE;	
														 ir_obj->echo_flag = RT_FALSE;
														 break;
												 }
					case REG_CONTROL_DATA:
												 {
														 char cmd[18] = {':',ir_obj->device_add[0],ir_obj->device_add[1],'0','6','A','0','1','1',write_data[0]&0x7f,write_data[1]&0x7f,write_data[2]&0x7f,write_data[3]&0x7f};
														 ir_obj->get_lrc(cmd+1,12,cmd+13); //添加LRC校验码
														 cmd[15] = '\r';
														 cmd[16] = '\n';
														 rt_strncpy((char*)cmd_str,(char*)cmd,17);
														 rt_strncpy((char*)ir_obj->send_ir_cmd,(char*)cmd,17);
														 ir_obj->cmd_type = REG_CONTROL_DATA_W;
														 ir_obj->echo_flag = RT_FALSE;
														 break;
												 }
			default: break;
		}
}


/*传感器类型数据解析*/
void device_type_get(void *obj)
{
	  struct IR_tag * ir_obj = (struct IR_tag *)obj;
	  uint8_t i = 0;
	  char device_type[8]={0};
		char temp[8];
		char device[20];
		uint8_t num_of_byte = ir_obj->num_of_response_byte*2;
	  rt_memset(temp,'\0',8);
		rt_memset(device_type,'\0',8);
		rt_memset(device,0x20,17);
		for(;i<num_of_byte;i++)
	  {
				device_type[i] = ir_obj->response_raw_data[DEVICE_TYPE_START_OFFSET+i];
		}
	  Device_type_strhex_to_str(device_type,temp,sizeof(temp));
		ascii_hex(temp,device,sizeof(device));
		rt_memset(ir_obj->obtained_val.device_type,0,sizeof(ir_obj->obtained_val.device_type));
		rt_memcpy(ir_obj->obtained_val.device_type,temp,rt_strlen(temp));
	  //rt_kprintf("Sensor Type: %s\n",temp); 
}


/*自动搜索传感器地址应答响应处理*/
void auto_device_add_check(void *obj)
{
	    struct IR_tag * ir_obj = (struct IR_tag *)obj;
	    //rt_kprintf("device Add Found!!!!!!\n");
			ir_obj->auto_device_find_flag = RT_TRUE; 	 
}
/*
//////在快速模式填数值
void format_gas_concentration_switch(struct IR_tag *ir_obj) 
{
    // 1. 预先取出快速模式和标准模式的数据
    float quick_data = ir_obj->obtained_val.correted_raw_data;      // 快速模式数据源
    float std_data   = ir_obj->obtained_val.median_filtering_data;  // 标准模式数据源

    // 2. 根据 uint_fra 确定格式和单位（两种模式共用同一套格式）
    const char *format_str = NULL;
    const char *unit_str = NULL;
    switch(ir_obj->obtained_val.uint_fra) 
    {
        case 1: format_str = "%.2f"; unit_str = "PPM"; break;
        case 2: format_str = "%.1f"; unit_str = "PPM"; break;
        case 3: format_str = "%.0f"; unit_str = "PPM"; break;
        case 4: format_str = "%.3f"; unit_str = "Vol%"; break;
        case 5: format_str = "%.2f"; unit_str = "Vol%"; break;
        case 6: format_str = "%.1f"; unit_str = "Vol%"; break;
        case 7: format_str = "%.2f"; unit_str = "%UEG"; break;
        case 8: format_str = "%.1f"; unit_str = "%UEG"; break;
        default: return; // 无效的 frac，直接退出
    }

    // ★★★ 3. 核心修改：同时格式化快速模式和标准模式，存入全局变量 ★★★
    if (format_str && unit_str) {
        snprintf(g_quick_conc, sizeof(g_quick_conc), format_str, quick_data);
        snprintf(g_std_conc,   sizeof(g_std_conc),   format_str, std_data);
    }

    // 4. 原有的主显示逻辑（根据当前模式选择数据）
    float data_to_format;
    switch(get_measuring_mode()) 
    {
        case QUICK_MODE:
            data_to_format = quick_data;   // 直接使用上面取出的值
            break;
        case STANDARD_MODE:
            data_to_format = std_data;     // 直接使用上面取出的值
            break;
        case PRECISIE_MODE:
            data_to_format = ir_obj->obtained_val.kalman_filtering_data;
            break;
        default:
            return;
    }

    // 5. 格式化主显示字符串
    if (format_str && unit_str) {
        snprintf(ir_obj->obtained_val.gas_concentration, 
                 sizeof(ir_obj->obtained_val.gas_concentration),
                 format_str, data_to_format);
        // 拷贝单位
        size_t unit_len = strlen(unit_str);
        size_t max_copy = sizeof(ir_obj->obtained_val.gas_conc_ch) - 1;
        size_t copy_len = unit_len < max_copy ? unit_len : max_copy;
        memcpy(ir_obj->obtained_val.gas_conc_ch, unit_str, copy_len);
        ir_obj->obtained_val.gas_conc_ch[copy_len] = '\0';
    }
	}*/
	////
/* 未稳定跟快速，稳定后跟滤波（逻辑对齐 20260622） */
#define PICK_CH_STD   0U
#define PICK_CH_PREC  1U

/* IR1：中值(有效窗) → 一阶(标准) / 卡尔曼(精确)（对齐 20260622） */
static void ir1_run_filter(struct IR_tag *ir_obj)
{
    float median_raw;
    float alpha;
    int win_size;
    int actual_win;
    int current_idx;
    int i;
    int src_idx;

    alpha = g_filter_alpha;
    win_size = (int)g_filter_median_size;
    median_raw = ir_obj->obtained_val.correted_raw_data;

    ir_obj->obtained_val.sensor_raw_data_array[ir_obj->obtained_val.sensor_raw_data_array_index] =
        ir_obj->obtained_val.correted_raw_data;
    ir_obj->obtained_val.sensor_raw_data_array_index =
        (uint8_t)((ir_obj->obtained_val.sensor_raw_data_array_index + 1U) % MAX_MEDIAN_FILTER_SIZE);

    if (ir_obj->valid_sample_count < MAX_MEDIAN_FILTER_SIZE)
    {
        ir_obj->valid_sample_count++;
    }

    if (win_size < 3)
    {
        win_size = 3;
    }
    if (win_size > MAX_MEDIAN_FILTER_SIZE)
    {
        win_size = MAX_MEDIAN_FILTER_SIZE;
    }
    actual_win = (win_size < (int)ir_obj->valid_sample_count) ?
                 win_size : (int)ir_obj->valid_sample_count;

    if (actual_win >= 3)
    {
        current_idx = (int)ir_obj->obtained_val.sensor_raw_data_array_index;
        for (i = 0; i < actual_win; i++)
        {
            src_idx = (current_idx - 1 - i + MAX_MEDIAN_FILTER_SIZE) % MAX_MEDIAN_FILTER_SIZE;
            ir_obj->temp_filter_buf[i] = ir_obj->obtained_val.sensor_raw_data_array[src_idx];
        }
        median_raw = midian_flitering(ir_obj->temp_filter_buf, (unsigned int)actual_win);
    }

    ir_obj->Filt.MedOut = median_raw;
    ir_obj->obtained_val.median_filtered_data_array[ir_obj->obtained_val.median_filtered_data_array_index] =
        median_raw;
    ir_obj->obtained_val.median_filtered_data_array_index =
        (uint8_t)((ir_obj->obtained_val.median_filtered_data_array_index + 1U) % MAX_MEDIAN_FILTER_SIZE);

    if (ir_obj->Filt.FirstInit != 0U)
    {
        ir_obj->Filt.Filt1st = median_raw;
        ir_obj->Filt.FirstInit = 0U;
    }
    else
    {
        ir_obj->Filt.Filt1st = alpha * median_raw
                             + (1.0f - alpha) * ir_obj->Filt.Filt1st;
    }
    ir_obj->obtained_val.median_filtering_data = ir_obj->Filt.Filt1st;

    if (actual_win < 3)
    {
        ir_obj->obtained_val.kalman_filtering_data =
            ir_obj->obtained_val.correted_raw_data;
    }
    else
    {
        ir_obj->obtained_val.kalman_filtering_data = KalmanFilter(median_raw);
    }
}

/*
 * 单阈值：平常用滤波；|快−滤|>Thr 立即快跟；
 * 快跟时连续 StableN 拍 |快−滤|<=Thr 再回滤波。
 */
static float pick_quick_until_stable(struct IR_tag *ir_obj, float filtered_v, uint8_t ch)
{
    float quick_v;
    float diff_v;
    float out_v;
    float thr;
    uint8_t win_size;
    uint8_t win_full;
    uint8_t need_cnt;
    uint8_t over_thr;
    uint8_t *p_stable;
    uint8_t *p_cnt;

    thr = g_filter_stable_thr;
    need_cnt = g_filter_stable_cnt;
    if ((need_cnt < 1U) || (need_cnt > 20U))
    {
        need_cnt = 3U;
    }

    quick_v = ir_obj->obtained_val.correted_raw_data;
    diff_v = fabsf(quick_v - filtered_v);
    out_v = filtered_v;
    win_size = g_filter_median_size;
    if (win_size < 3U)
    {
        win_size = 3U;
    }
    win_full = (ir_obj->valid_sample_count >= win_size) ? 1U : 0U;
    over_thr = (diff_v > thr) ? 1U : 0U;

    switch (ch)
    {
        case PICK_CH_PREC:
            p_stable = &ir_obj->Filt.StablePrec;
            p_cnt = &ir_obj->Filt.CntPrec;
            break;
        case PICK_CH_STD:
        default:
            p_stable = &ir_obj->Filt.StableStd;
            p_cnt = &ir_obj->Filt.CntStd;
            break;
    }

    switch (win_full)
    {
        case 0U:
            /* 窗未满：滤波未就绪，暂跟快速；保持 Stable=1，满窗后默认滤波 */
            *p_cnt = 0U;
            out_v = quick_v;
            break;
        default:
            switch (over_thr)
            {
                case 1U:
                    /* 一旦超阈 → 快速跟随 */
                    *p_stable = 0U;
                    *p_cnt = 0U;
                    out_v = quick_v;
                    break;
                default:
                    switch (*p_stable)
                    {
                        case 1U:
                            out_v = filtered_v;
                            break;
                        default:
                            /* 连续 N 拍低于阈值 → 回滤波 */
                            if (*p_cnt < need_cnt)
                            {
                                (*p_cnt)++;
                            }
                            if (*p_cnt >= need_cnt)
                            {
                                *p_stable = 1U;
                                out_v = filtered_v;
                            }
                            else
                            {
                                out_v = quick_v;
                            }
                            break;
                    }
                    break;
            }
            break;
    }

    return out_v;
}

void format_gas_concentration_switch(struct IR_tag *ir_obj) 
{
    float data_to_format;
    float quick_v;

    if (ir_obj == NULL) {
        rt_kprintf("format_gas_concentration_switch: ir_obj is NULL!\n");
        return;
    }

    quick_v = ir_obj->obtained_val.correted_raw_data;

    switch(get_measuring_mode())
    {
        case QUICK_MODE:
            data_to_format = quick_v;
            break;
        case STANDARD_MODE:
            data_to_format = pick_quick_until_stable(
                ir_obj, ir_obj->obtained_val.median_filtering_data, PICK_CH_STD);
            break;
        case PRECISIE_MODE:
            data_to_format = pick_quick_until_stable(
                ir_obj, ir_obj->obtained_val.kalman_filtering_data, PICK_CH_PREC);
            break;
        default:
            data_to_format = quick_v;
            break;
    }

    /* NaN/Inf：回退快速值，避免主界面空白/一直 0 */
    if (isnan(data_to_format) || isinf(data_to_format)) {
        if (isnan(quick_v) || isinf(quick_v)) {
            data_to_format = ir_obj->obtained_val.gas_concentration_float;
        } else {
            data_to_format = quick_v;
        }
    }
    if (isnan(data_to_format) || isinf(data_to_format) ||
        data_to_format < -1000.0f || data_to_format > 100000.0f) {
        data_to_format = 0.0f;
    }

    // 设定默认格式
    const char *format_str = "%.2f";
    const char *unit_str = "PPM";

    switch(ir_obj->obtained_val.uint_fra) 
    {
        case 1: format_str = "%.2f"; unit_str = "PPM"; break;
        case 2: format_str = "%.1f"; unit_str = "PPM"; break;
        case 3: format_str = "%.0f"; unit_str = "PPM"; break;
        case 4: format_str = "%.3f"; unit_str = "Vol%"; break;
        case 5: format_str = "%.2f"; unit_str = "Vol%"; break;
        case 6: format_str = "%.1f"; unit_str = "Vol%"; break;
        case 7: format_str = "%.2f"; unit_str = "%UEG"; break;
        case 8: format_str = "%.1f"; unit_str = "%UEG"; break;
        default:
            rt_kprintf("Warning: uint_fra=%d, using default format.\n", ir_obj->obtained_val.uint_fra);
            break;
    }

    // 格式化主显示（使用 snprintf 安全）
    memset(ir_obj->obtained_val.gas_concentration, 0, sizeof(ir_obj->obtained_val.gas_concentration));
    snprintf(ir_obj->obtained_val.gas_concentration, 
             sizeof(ir_obj->obtained_val.gas_concentration),
             format_str, data_to_format);
    // 确保字符串以 '\0' 结尾
    ir_obj->obtained_val.gas_concentration[sizeof(ir_obj->obtained_val.gas_concentration)-1] = '\0';

    // 拷贝单位
    size_t unit_len = strlen(unit_str);
    size_t max_copy = sizeof(ir_obj->obtained_val.gas_conc_ch) - 1;
    size_t copy_len = unit_len < max_copy ? unit_len : max_copy;
    memset(ir_obj->obtained_val.gas_conc_ch, 0, sizeof(ir_obj->obtained_val.gas_conc_ch));
    memcpy(ir_obj->obtained_val.gas_conc_ch, unit_str, copy_len);
    ir_obj->obtained_val.gas_conc_ch[copy_len] = '\0';
}
/*
	//////原代码
void format_gas_concentration_switch(struct IR_tag *ir_obj) 
{
    // 获取数据源
    float data_to_format;
    switch(get_measuring_mode()) 
		{
        case QUICK_MODE:
					  //rt_kprintf("QUICK_MODE\n");
            //data_to_format = ir_obj->obtained_val.sensor_raw_data;
            data_to_format = ir_obj->obtained_val.correted_raw_data;// qin 260316 取一次修正值
				    //rt_kprintf("sensor_raw_data:%.2f\n",data_to_format);
            break;
        case STANDARD_MODE: //中值模式
					  //rt_kprintf("STANDARD_MODE\n");
					  data_to_format = ir_obj->obtained_val.median_filtering_data;
				    //rt_kprintf("median_filtering_data:%.2f\n",data_to_format);
            break;
        case PRECISIE_MODE://卡尔曼模式
            data_to_format = ir_obj->obtained_val.kalman_filtering_data;
				    //rt_kprintf("kalman_filtering_data:%.2f\n",data_to_format);
				    //rt_kprintf("PRECISIE_MODE\n");
            break;
        default:
            return; //或设置默认值
    }

    // 根据frac选择格式和单位
    const char *format_str = NULL;
    const char *unit_str = NULL;

    switch(ir_obj->obtained_val.uint_fra) 
		{
        case 1: format_str = "%.2f"; unit_str = "PPM"; break;
        case 2: format_str = "%.1f"; unit_str = "PPM"; break;
        case 3: format_str = "%.0f"; unit_str = "PPM"; break;
        case 4: format_str = "%.3f"; unit_str = "Vol%"; break;
        case 5: format_str = "%.2f"; unit_str = "Vol%"; break;
        case 6: format_str = "%.1f"; unit_str = "Vol%"; break;
        case 7: format_str = "%.2f"; unit_str = "%UEG"; break;
        case 8: format_str = "%.1f"; unit_str = "%UEG"; break;
        default: return; // 无效的frac
    }
    
    // 应用格式化
    if (format_str && unit_str) 	
	  {
        snprintf(ir_obj->obtained_val.gas_concentration, 
                 sizeof(ir_obj->obtained_val.gas_concentration),
                 format_str, 
                 data_to_format);
        // 安全拷贝单位
        size_t unit_len = strlen(unit_str);
        size_t max_copy = sizeof(ir_obj->obtained_val.gas_conc_ch) - 1;
        size_t copy_len = unit_len < max_copy ? unit_len : max_copy;

        memcpy(ir_obj->obtained_val.gas_conc_ch, unit_str, copy_len);
        ir_obj->obtained_val.gas_conc_ch[copy_len] = '\0';
    }
}
*/

extern uint8_t SHOW_SEND_CMD;

/*气体浓度数据解析*/
void gas_concentration_get(void *obj)
{
	  struct IR_tag * ir_obj = (struct IR_tag *)obj;
	  char *endptr;
	  float k,b;
      static uint8_t zero_point_cnt = 0;
	  float correction_calculated = 0.0f;
	  char gas_concentration[5]; /* 4位hex + '\0'，否则 strtol 会读越界 */
	  uint8_t num_of_byte;
      static float temp;
	  long conc_l;

	  (void)zero_point_cnt;
	  (void)correction_calculated;
	  rt_memset(gas_concentration, 0, sizeof(gas_concentration));
	  num_of_byte = ir_obj->num_of_response_byte*2;
	  memset(ir_obj->obtained_val.gas_con_hex,0,10);
	  conc_l = 0L;
	  endptr = RT_NULL;

	
	////////////////////////////////////////////////////
	///////////////////////////////////////////////////
	//1. 提取指令数据进行处理生成浓度
	  gas_concentration[0] = ir_obj->response_raw_data[GAS_CONCETRATION_OFFSET+0];
	  gas_concentration[1] = ir_obj->response_raw_data[GAS_CONCETRATION_OFFSET+1];
		gas_concentration[2] = ir_obj->response_raw_data[GAS_CONCETRATION_OFFSET+2];
		gas_concentration[3] = ir_obj->response_raw_data[GAS_CONCETRATION_OFFSET+3];
	  gas_concentration[4] = '\0';
	  memcpy(ir_obj->obtained_val.gas_con_hex,gas_concentration,4);
	  if(SHOW_SEND_CMD)
		{
			  rt_kprintf("\ngas concentration read:\n");
				rt_kprintf("response_byte:%d\n",ir_obj->num_of_response_byte);
				rt_kprintf("num_of_byte:%d\n",num_of_byte);
				rt_kprintf("RAW:%s",ir_obj->response_raw_data);
				rt_kprintf("gas_concentration[0]:%c\n",gas_concentration[0]);
				rt_kprintf("gas_concentration[1]:%c\n",gas_concentration[1]);
				rt_kprintf("gas_concentration[2]:%c\n",gas_concentration[2]);
				rt_kprintf("gas_concentration[3]:%c\n",gas_concentration[3]);
		}

	/* 字符串十六进制转为10进制（必须带结束符） */
		conc_l = strtol(gas_concentration, &endptr, 16);
		if (conc_l > 50000L)
		{
				rt_memset(gas_concentration, '0', 4);
				gas_concentration[4] = '\0';
				conc_l = (65535L - conc_l) * -1L;
		}
		ir_obj->obtained_val.gas_concentration_dec = (int32_t)conc_l;
	  //ir_obj->obtained_val.gas_concentration_dec = strhex_to_Dec(gas_concentration);
		/*将读到的浓度十六进制转换为十进制再乘以一个系数，系数在开机时已经被读取并保存到了ir_obj->obtained_val.fraction_unit变量中*/  
    
		///////50ppm*0.001 ///
		//temp做原始采集浓度值传递变量/////
		/*将气体浓度十六进制数值转换为十进制数并乘以系数 */		
		// ★★★ 兜底：如果 fraction_unit 无效（<=0），强制设为默认值 0.01 ★★★
if (ir_obj->obtained_val.fraction_unit <= 0.0f) {
    ir_obj->obtained_val.fraction_unit = 0.01f;
    rt_kprintf("Warning: fraction_unit is 0, set to default 0.01\n");
}
	  if (ir_obj == get_ir1_handler())
	  {
	      /* New 50 ppm sensor uses an independent concentration scale. */
	      temp = ir_obj->obtained_val.gas_concentration_dec * 0.01f;
	  }
	  else
	  {
	      /* Keep the original scale reported by the 1000 ppm sensor. */
	      temp = ir_obj->obtained_val.gas_concentration_dec *
	             ir_obj->obtained_val.fraction_unit;
	  }
        
    //rt_kprintf("gas_concentration_float :%.2f\n",ir_obj->obtained_val.gas_concentration_float);
		//修正系数读取成功就用修正数据否则使用原始数据
		
		
		
    if(ir_obj == get_ir1_handler() && get_ir1_handler()->obtained_val.is_out_of_range == RT_FALSE)
		{
     ir_obj->obtained_val.sensor_raw_data = temp;
     /* 每拍更新 float，供 main_page 切量程；去重只约束滤波灌窗 */
     ir_obj->obtained_val.gas_concentration_float = temp;

   if (fabs(temp - ir_obj->Filt.LastRaw) != 0.0f)
	{
         ir_obj->Filt.LastRaw = temp;

						if(get_ir_coefficient_read_sta()==1)
						{
									/* X1≈X0 时禁止除零，否则 NaN 导致主界面无有效数值 */
									if (fabsf(get_ir_coefficient_X1() - get_ir_coefficient_X0()) > 1e-6f)
									{
											k = (get_ir_coefficient_Y1() - get_ir_coefficient_Y0()) /
											    (get_ir_coefficient_X1() - get_ir_coefficient_X0());
											b =  get_ir_coefficient_Y0() - k *  get_ir_coefficient_X0();
											ir_obj->obtained_val.correted_raw_data =
											    k * ir_obj->obtained_val.gas_concentration_float + b;
									}
									else
									{
											ir_obj->obtained_val.correted_raw_data =
											    ir_obj->obtained_val.gas_concentration_float;
									}
						}
						else
						{
								ir_obj->obtained_val.correted_raw_data = ir_obj->obtained_val.gas_concentration_float;
						}

						/* 中值 → 一阶(标准) / 卡尔曼(精确) */
						ir1_run_filter(ir_obj);
	}
						rt_memset(ir_obj->obtained_val.gas_conc_ch,0,sizeof(ir_obj->obtained_val.gas_conc_ch));
						format_gas_concentration_switch(ir_obj);
		
}

		else
			
		{
			      ir_obj->obtained_val.sensor_raw_data = temp;
			      ir_obj->obtained_val.gas_concentration_float = temp;
			      ir_obj->obtained_val.correted_raw_data = temp;
			      ir_obj->obtained_val.kalman_filtering_data = temp;
			      ir_obj->obtained_val.median_filtering_data = temp;
			      ir_obj->Filt.MedOut = temp;
					  rt_memset(ir_obj->obtained_val.gas_conc_ch,0,sizeof(ir_obj->obtained_val.gas_conc_ch));
						format_gas_concentration_switch(ir_obj);
		}
		#if 0
		switch(ir_obj->obtained_val.uint_fra)
		{
				case 1:
					    switch(get_measuring_mode())
							{
										case QUICK_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.2f",ir_obj->obtained_val.sensor_raw_data );
												break;
										case STANDARD_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.2f",ir_obj->obtained_val.median_filtering_data );
												break;
										case PRECISIE_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.2f",ir_obj->obtained_val.kalman_filtering_data );
												break;
										default:break;
							}
							
				      rt_memcpy(ir_obj->obtained_val.gas_conc_ch,"PPM",sizeof("PPM"));
				      //rt_kprintf("ir_obj->gas_con1:%s\n",ir_obj->obtained_val.gas_concentration); 
							break;
				case 2:
					    switch(get_measuring_mode())
							{
										case QUICK_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.1f",ir_obj->obtained_val.sensor_raw_data );
												break;
										case STANDARD_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.1f",ir_obj->obtained_val.median_filtering_data );
												break;
										case PRECISIE_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.1f",ir_obj->obtained_val.kalman_filtering_data );
												break;
										default:break;
							}
				      rt_memcpy(ir_obj->obtained_val.gas_conc_ch,"PPM",sizeof("PPM")); 
				      //rt_kprintf("ir_obj->gas_con2:%s\n",ir_obj->obtained_val.gas_concentration);   
				      break;
				case 3:
							switch(get_measuring_mode())
							{
										case QUICK_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.0f",ir_obj->obtained_val.sensor_raw_data );
												break;
										case STANDARD_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.0f",ir_obj->obtained_val.median_filtering_data );
												break;
										case PRECISIE_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.0f",ir_obj->obtained_val.kalman_filtering_data );
												break;
										default:break;
							}
				      rt_memcpy(ir_obj->obtained_val.gas_conc_ch,"PPM",sizeof("PPM"));
							break;
				case 4:
				      switch(get_measuring_mode())
							{
										case QUICK_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.3f",ir_obj->obtained_val.sensor_raw_data );
												break;
										case STANDARD_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.3f",ir_obj->obtained_val.median_filtering_data );
												break;
										case PRECISIE_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.3f",ir_obj->obtained_val.kalman_filtering_data );
												break;
										default:break;
							}
				      rt_memcpy(ir_obj->obtained_val.gas_conc_ch,"Vol%",sizeof("Vol%"));
							break;
				case 5:
					    switch(get_measuring_mode())
							{
										case QUICK_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.2f",ir_obj->obtained_val.sensor_raw_data );
												break;
										case STANDARD_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.2f",ir_obj->obtained_val.median_filtering_data );
												break;
										case PRECISIE_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.2f",ir_obj->obtained_val.kalman_filtering_data );
												break;
										default:break;
							}
				      rt_memcpy(ir_obj->obtained_val.gas_conc_ch,"Vol%",sizeof("Vol%"));
							break;
				case 6:
					    switch(get_measuring_mode())
							{
										case QUICK_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.1f",ir_obj->obtained_val.sensor_raw_data );
												break;
										case STANDARD_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.1f",ir_obj->obtained_val.median_filtering_data );
												break;
										case PRECISIE_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.1f",ir_obj->obtained_val.kalman_filtering_data );
												break;
										default:break;
							}
				      rt_memcpy(ir_obj->obtained_val.gas_conc_ch,"Vol%",sizeof("Vol%"));
							break;
				case 7:
					    switch(get_measuring_mode())
							{
										case QUICK_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.2f",ir_obj->obtained_val.sensor_raw_data );
												break;
										case STANDARD_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.2f",ir_obj->obtained_val.median_filtering_data );
												break;
										case PRECISIE_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.2f",ir_obj->obtained_val.kalman_filtering_data );
												break;
										default:break;
							}
				      rt_memcpy(ir_obj->obtained_val.gas_conc_ch,"%UEG",sizeof("%UEG"));
							break;
				case 8:
					    switch(get_measuring_mode())
							{
										case QUICK_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.1f",ir_obj->obtained_val.sensor_raw_data );
												break;
										case STANDARD_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.1f",ir_obj->obtained_val.median_filtering_data );
												break;
										case PRECISIE_MODE:
											  snprintf(ir_obj->obtained_val.gas_concentration,sizeof(ir_obj->obtained_val.gas_concentration),"%.1f",ir_obj->obtained_val.kalman_filtering_data );
												break;
										default:break;
							}
				      rt_memcpy(ir_obj->obtained_val.gas_conc_ch,"%UEG",sizeof("%UEG"));
							break;
				default:break;
		}	 
		#endif 
		  
}

/*解析传感器软件版本值*/
void software_version_get(void *obj)
{
	  struct IR_tag * ir_obj = (struct IR_tag *)obj;
		//rt_kprintf("software_version_get\n");
	  uint8_t i = 0;
	  char software_version[15];
	  char s_temp[15];
	  uint8_t num_of_byte = ir_obj->num_of_response_byte*2;
	  rt_memset(s_temp,'\0',15);
	  rt_memset(software_version,'\0',15);
	  for(;i<num_of_byte;i++)
	  {
				software_version[i] = ir_obj->response_raw_data[SOFTWARE_VERSION_OFFSET+i];
		}
		version_strhex_to_str(software_version,s_temp,sizeof(s_temp));
		ascii_hex(s_temp,ir_obj->obtained_val.software_version,sizeof(ir_obj->obtained_val.software_version));
	  //rt_kprintf("software_version:%s\n",ir_obj->obtained_val.software_version);
}


/*解析传感器内部唯一ID值*/
void device_unique_id_get(void *obj)
{
	  struct IR_tag * ir_obj = (struct IR_tag *)obj;
		//rt_kprintf("device_unique_id_get\n");
	  uint8_t i = 0;
	  char unique_id[17];
	  char s_temp[12];
	  uint8_t num_of_byte = ir_obj->num_of_response_byte*2;
	  rt_memset(s_temp,'\0',12);
	  rt_memset(unique_id,'\0',17);
	  for(;i<num_of_byte;i++)
	  {
				unique_id[i] = ir_obj->response_raw_data[INTERNAL_ID_OFFSET+i];
		}
		unique_id_transfer(unique_id,s_temp,sizeof(s_temp));
		ascii_hex(s_temp,ir_obj->obtained_val.unique_device_num,sizeof(ir_obj->obtained_val.unique_device_num));
	  //rt_kprintf("Sensor unique_id:%s\n",ir_obj->obtained_val.unique_device_num);
}






/*满量程校准时读取解析--0x0054--量程参考值*/
void span_gas_reading_process(void *obj)
{
	  struct IR_tag * ir_obj = (struct IR_tag *)obj;
		//rt_kprintf("span_gas_reading_process\n");

	  char *endptr; 
	  char gas_reading[4];
	  rt_memset(gas_reading,0,4);
	  uint8_t num_of_byte = ir_obj->num_of_response_byte*2;
	  rt_memset(ir_obj->obtained_val.span_gas_reading,0,sizeof(ir_obj->obtained_val.span_gas_reading));
		rt_memset(ir_obj->obtained_val.span_gas_reading_dec,0,sizeof(ir_obj->obtained_val.span_gas_reading_dec));
	  
	  ir_obj->obtained_val.span_gas_reading[0] = ir_obj->response_raw_data[SPAN_GAS_READING_OFFSET+0];
	  ir_obj->obtained_val.span_gas_reading[1] = ir_obj->response_raw_data[SPAN_GAS_READING_OFFSET+1];
	  ir_obj->obtained_val.span_gas_reading[2] = ir_obj->response_raw_data[SPAN_GAS_READING_OFFSET+2];
	  ir_obj->obtained_val.span_gas_reading[3] = ir_obj->response_raw_data[SPAN_GAS_READING_OFFSET+3];
	  ir_obj->obtained_val.span_gas_reading[4] = '\0';
	  ir_obj->obtained_val.span_reading_dec = (int32_t)strtol(ir_obj->obtained_val.span_gas_reading,&endptr,16);
	  if(SHOW_SEND_CMD)
		{
			  rt_kprintf("\n0x0054 span reference value read:\n");
				rt_kprintf("response_byte:%d\n",ir_obj->num_of_response_byte);
				rt_kprintf("num_of_byte:%d\n",num_of_byte);
				rt_kprintf("RAW:%s\n",ir_obj->response_raw_data);
				rt_kprintf("span_gas_reading[0]:%c\n",ir_obj->obtained_val.span_gas_reading[0]);
				rt_kprintf("span_gas_reading[1]:%c\n",ir_obj->obtained_val.span_gas_reading[1]);
				rt_kprintf("span_gas_reading[2]:%c\n",ir_obj->obtained_val.span_gas_reading[2]);
				rt_kprintf("span_gas_reading[3]:%c\n",ir_obj->obtained_val.span_gas_reading[3]);
				rt_kprintf("span_reading_dec:%d\n",ir_obj->obtained_val.span_reading_dec); 
		}
		snprintf(ir_obj->obtained_val.span_gas_reading_dec,sizeof(ir_obj->obtained_val.span_gas_reading_dec),"%d",ir_obj->obtained_val.span_reading_dec);
}


/*零点强度数据解析*/
void IR_4TAGNUE_read_process(void *obj)
{
	  struct IR_tag * ir_obj = (struct IR_tag *)obj;

	  char IR_4TAGNUE_reading[4];
	  rt_memset(IR_4TAGNUE_reading,0,4);
	  uint8_t num_of_byte = ir_obj->num_of_response_byte*2;
	  rt_memset(ir_obj->obtained_val.IR_4tague,0,sizeof(ir_obj->obtained_val.IR_4tague));
	  ir_obj->obtained_val.IR_4tague[0] =  ir_obj->response_raw_data[ZERO_GAS_READING_OFFSET+0];
	  ir_obj->obtained_val.IR_4tague[1] =  ir_obj->response_raw_data[ZERO_GAS_READING_OFFSET+1];
	  ir_obj->obtained_val.IR_4tague[2] =  ir_obj->response_raw_data[ZERO_GAS_READING_OFFSET+2];
	  ir_obj->obtained_val.IR_4tague[3] =  ir_obj->response_raw_data[ZERO_GAS_READING_OFFSET+3]; 
	  if(SHOW_SEND_CMD)
		{
			  rt_kprintf("\n0x0047 IR_4tague read:\n");
				rt_kprintf("response_byte:%d\n",ir_obj->num_of_response_byte);
				rt_kprintf("num_of_byte:%d\n",num_of_byte);
				rt_kprintf("RAW:%s\n",ir_obj->response_raw_data);
				rt_kprintf("IR_4tague[0]:%c\n",ir_obj->obtained_val.IR_4tague[0]);
				rt_kprintf("IR_4tague[1]:%c\n",ir_obj->obtained_val.IR_4tague[1]);
				rt_kprintf("IR_4tague[2]:%c\n",ir_obj->obtained_val.IR_4tague[2]);
				rt_kprintf("IR_4tague[3]:%c\n",ir_obj->obtained_val.IR_4tague[3]);
		}
}



//零点强度写响应处理
void IR_4TAGNUE_write_process(void *obj)
{
	  struct IR_tag * ir_obj = (struct IR_tag *)obj;
	  rt_kprintf("IR_4TAGNUE write processed:%s\n",ir_obj->response_raw_data); 
		ir_obj->obtained_val.zero_cal_sta = RT_TRUE;
}

//满量程校准确认响应
void ir_span_cal_process(void *obj)
{
	   struct IR_tag * ir_obj = (struct IR_tag *)obj;
	   rt_kprintf("span cal processed:%s\n",ir_obj->response_raw_data);
	   ir_obj->obtained_val.span_cal_sta = RT_TRUE;
	   set_ir_ops(MAIN_PAGE); 
}


/*系数和单位解析*/
void fraction_unit_get(void *obj)
{
	  struct IR_tag * ir_obj = (struct IR_tag *)obj;
		
	  uint8_t val=0;
    val = (ir_obj->response_raw_data[FRACTION_UNIT_OFFSET+3])-'0';
	  ir_obj->obtained_val.uint_fra = val;
	  rt_memset(ir_obj->obtained_val.fraction_unit_ch,0,sizeof(ir_obj->obtained_val.fraction_unit_ch));
	  switch(val)
		{
				case 1:
				     {
							  ir_obj->obtained_val.fraction_unit = 0.01; //ppm*0.01
							  rt_memcpy(ir_obj->obtained_val.fraction_unit_ch,"PPM",sizeof("ppm"));
						    break;
						 }
			  case 2:
				     {
							  ir_obj->obtained_val.fraction_unit = 0.1; //ppm*0.1
							  rt_memcpy(ir_obj->obtained_val.fraction_unit_ch,"PPM",sizeof("ppm"));
						    break;
						 }
			  case 3:
				     {
							  ir_obj->obtained_val.fraction_unit = 1; //ppm*1
							  rt_memcpy(ir_obj->obtained_val.fraction_unit_ch,"PPM",sizeof("ppm"));
						    break;
						 }
				case 4:
				     {
							  ir_obj->obtained_val.fraction_unit = 0.001; //vol%*0.001
							  rt_memcpy(ir_obj->obtained_val.fraction_unit_ch,"VOL%",sizeof("vol%"));
						    break;
						 }
			  case 5:
				     {
							  ir_obj->obtained_val.fraction_unit = 0.01; //vol%*0.01
							  rt_memcpy(ir_obj->obtained_val.fraction_unit_ch,"VOL%",sizeof("vol%")); 
						    break;
						 }
			  case 6:
				     {
							  ir_obj->obtained_val.fraction_unit = 0.1; //vol%*0.1
							  rt_memcpy(ir_obj->obtained_val.fraction_unit_ch,"VOL%",sizeof("vol%")); 
						    break;
						 }
				case 7:
				     {
							  ir_obj->obtained_val.fraction_unit = 0.01; //%UEG*0.01
							  rt_memcpy(ir_obj->obtained_val.fraction_unit_ch,"%UEG",sizeof("%UEG")); 
						    break;
						 }
			  case 8:
				     {
							  ir_obj->obtained_val.fraction_unit = 0.1; //%UEG*0.1
							  rt_memcpy(ir_obj->obtained_val.fraction_unit_ch,"%UEG",sizeof("%UEG")); 
						    break;
						 } 
		}
		//rt_kprintf("%s unit:%s\n",ir_obj->dev_name,ir_obj->obtained_val.fraction_unit_ch);
		//rt_kprintf("len:%d\n",rt_strlen(ir_obj->obtained_val.fraction_unit_ch));
}


//测量值压力补偿
void IR_compensate_gas_reading(struct IR_tag * ir_obj,float pressure_mbar)
{
	  float delta_P = 0;
	  delta_P = pressure_mbar - (float)1013.0f; 
		ir_obj->obtained_val.compensated_gas_concentration = (ir_obj->obtained_val.gas_concentration_float*1000)/( delta_P +1000); 
}



void modbus_addr_process(void *obj)
{
		rt_kprintf("modbus_addr_process\n");
}


void mod_value_get(void *obj)
{
		rt_kprintf("mod_value_get\n");
}

/*温度数据解析*/
void t_MODULE_get(void *obj)
{
	  struct IR_tag * ir_obj = (struct IR_tag *)obj;
	  uint8_t i = 0;
	  int temp = 0;
	  char* endl;
	  if(ir_obj->is_IR_exist)
		{
					//rt_kprintf("module temp:%s\n",ir_obj->response_raw_data);
					rt_memset(ir_obj->obtained_val.module_temp, 0,
					          sizeof(ir_obj->obtained_val.module_temp));
					uint8_t num_of_byte = ir_obj->num_of_response_byte*2;
			    ir_obj->obtained_val.module_temp[0] = ir_obj->response_raw_data[MODULE_TEMP_OFFSET+0];
			    ir_obj->obtained_val.module_temp[1] = ir_obj->response_raw_data[MODULE_TEMP_OFFSET+1];
			    ir_obj->obtained_val.module_temp[2] = ir_obj->response_raw_data[MODULE_TEMP_OFFSET+2];
			    ir_obj->obtained_val.module_temp[3] = ir_obj->response_raw_data[MODULE_TEMP_OFFSET+3];
			    ir_obj->obtained_val.module_temp[4] = '\0';
			    temp = strtol(ir_obj->obtained_val.module_temp,&endl,16);
			    if (ir_obj == get_ir1_handler())
			    {
			        ir_obj->obtained_val.module_Temp = (float)temp * g_filter_temp_k;
			    }
			    else
			    {
			        /* Keep the original 1000 ppm sensor temperature scale. */
			        ir_obj->obtained_val.module_Temp = (float)temp * 0.1f;
			    }
			    if(SHOW_SEND_CMD)
				  {
						    rt_kprintf("\nmodule temperature read:\n");
								rt_kprintf("response_byte:%d\n",ir_obj->num_of_response_byte);
								rt_kprintf("num_of_byte:%d\n",num_of_byte);
								rt_kprintf("RAW:%s\n",ir_obj->response_raw_data);
								rt_kprintf("module_temp[0]:%c\n",ir_obj->obtained_val.module_temp[0]);
								rt_kprintf("module_temp[1]:%c\n",ir_obj->obtained_val.module_temp[1]);
								rt_kprintf("module_temp[2]:%c\n",ir_obj->obtained_val.module_temp[2]);
								rt_kprintf("module_temp[3]:%c\n",ir_obj->obtained_val.module_temp[3]);
								rt_kprintf("temperature:%.2f\n", ir_obj->obtained_val.module_Temp); 
				  }
					rt_memset(ir_obj->obtained_val.T_Modual_val,0,sizeof(ir_obj->obtained_val.T_Modual_val));
					if (ir_obj == get_ir1_handler())
					{
						snprintf(ir_obj->obtained_val.T_Modual_val,sizeof(ir_obj->obtained_val.T_Modual_val),"%.2f",ir_obj->obtained_val.module_Temp);
					}
					else
					{
						snprintf(ir_obj->obtained_val.T_Modual_val,sizeof(ir_obj->obtained_val.T_Modual_val),"%.1f",ir_obj->obtained_val.module_Temp);
					}
		}
}

/*出厂零点数据解析*/
void fac_zero_point_get(void *obj)
{
	  struct IR_tag * ir_obj = (struct IR_tag *)obj;
	  uint8_t i = 0;
	  //int temp = 0;
	  rt_memset(ir_obj->obtained_val.fac_zero_point,0,sizeof(ir_obj->obtained_val.fac_zero_point));
	  uint8_t num_of_byte = ir_obj->num_of_response_byte*2;
	  ir_obj->obtained_val.fac_zero_point[0] = ir_obj->response_raw_data[FAC_ZERO_POINT_OFFSET+0];
	  ir_obj->obtained_val.fac_zero_point[1] = ir_obj->response_raw_data[FAC_ZERO_POINT_OFFSET+1];
	  ir_obj->obtained_val.fac_zero_point[2] = ir_obj->response_raw_data[FAC_ZERO_POINT_OFFSET+2];
	  ir_obj->obtained_val.fac_zero_point[3] = ir_obj->response_raw_data[FAC_ZERO_POINT_OFFSET+3];
	  if(SHOW_SEND_CMD)
		{
			    rt_kprintf("\n0x0059 factory default zero point read:\n");
					rt_kprintf("response_byte:%d\n",ir_obj->num_of_response_byte);
					rt_kprintf("num_of_byte:%d\n",num_of_byte);
					rt_kprintf("RAW:%s\n",ir_obj->response_raw_data);
					rt_kprintf("fac_zero_point[0]:%c\n",ir_obj->obtained_val.fac_zero_point[0]);
					rt_kprintf("fac_zero_point[1]:%c\n",ir_obj->obtained_val.fac_zero_point[1]);
					rt_kprintf("fac_zero_point[2]:%c\n",ir_obj->obtained_val.fac_zero_point[2]);
					rt_kprintf("fac_zero_point[3]:%c\n",ir_obj->obtained_val.fac_zero_point[3]);
			    rt_kprintf("write this data to IR_4tagnew to reset to factory zero point\n");
		}
}


/*出厂满量程数据解析*/
void fac_span_point_get(void *obj)
{
	  struct IR_tag * ir_obj = (struct IR_tag *)obj;
	  uint8_t i = 0;
	  rt_memset(ir_obj->obtained_val.fac_span_point,0,sizeof(ir_obj->obtained_val.fac_span_point));
	  uint8_t num_of_byte = ir_obj->num_of_response_byte*2;
	  ir_obj->obtained_val.fac_span_point[0] = ir_obj->response_raw_data[FAC_SPAN_POINT_OFFSET+0];
	  ir_obj->obtained_val.fac_span_point[1] = ir_obj->response_raw_data[FAC_SPAN_POINT_OFFSET+1];
	  ir_obj->obtained_val.fac_span_point[2] = ir_obj->response_raw_data[FAC_SPAN_POINT_OFFSET+2];
	  ir_obj->obtained_val.fac_span_point[3] = ir_obj->response_raw_data[FAC_SPAN_POINT_OFFSET+3];
	  if(SHOW_SEND_CMD)
		{
			    rt_kprintf("\n0x005A  factory default span point read:\n");
					rt_kprintf("response_byte:%d\n",ir_obj->num_of_response_byte);
					rt_kprintf("num_of_byte:%d\n",num_of_byte);
					rt_kprintf("RAW:%s\n",ir_obj->response_raw_data);
					rt_kprintf("fac_span_point[0]:%c\n",ir_obj->obtained_val.fac_span_point[0]);
					rt_kprintf("fac_span_point[1]:%c\n",ir_obj->obtained_val.fac_span_point[1]);
					rt_kprintf("fac_span_point[2]:%c\n",ir_obj->obtained_val.fac_span_point[2]);
					rt_kprintf("fac_span_point[3]:%c\n",ir_obj->obtained_val.fac_span_point[3]);
			    rt_kprintf("write this data to 0x0054 to reset to factory span point\n");
		}
 
}

//预热状态响应
void preheat_status_get(void *obj)
{
		struct IR_tag * ir_obj = (struct IR_tag *)obj;
	  uint8_t i = 0;
	  //int temp = 0;
	  rt_memset(ir_obj->obtained_val.preheat_sta,0,sizeof(ir_obj->obtained_val.preheat_sta));
	  uint8_t num_of_byte = ir_obj->num_of_response_byte*2;
	  for(i=0;i<num_of_byte;i++)
	  {
				ir_obj->obtained_val.preheat_sta[i] = ir_obj->response_raw_data[FAC_ZERO_POINT_OFFSET+i];
		}
	  rt_kprintf("preheat_sta:%c%c%c%c\n",ir_obj->obtained_val.preheat_sta[0],ir_obj->obtained_val.preheat_sta[1],ir_obj->obtained_val.preheat_sta[2],ir_obj->obtained_val.preheat_sta[3]);
}

void alarm_level_process(void *obj)
{
		rt_kprintf("alarm_level_process\n");
}

extern str_to_hex_t hexvalue[];
void status_get(void *obj)
{
	  struct IR_tag * ir_obj = (struct IR_tag *)obj;
	  uint8_t i = 0,j;
	  uint8_t sensor_status[4];
	  uint8_t status[4];
	  rt_memset(sensor_status,0,4);
	  rt_memset(status,0,4);
    uint8_t num_of_byte = ir_obj->num_of_response_byte*2;
	  //rt_kprintf("sta:%s\n",ir_obj->response_raw_data);
	  for(;i<num_of_byte;i++)
	  {
				sensor_status[i] = ir_obj->response_raw_data[6+i]; 
		}
	  //rt_kprintf("sensor_status:%s\n",sensor_status);
		for(i=0;i<4;i++)
		{
			  for(j=0;j<16;j++)
				{
							if(sensor_status[i]==hexvalue[j].ch)
							{
										status[i] = hexvalue[j].hex_val;
							}
				}
		}
	  //rt_kprintf("status:%x%x%x%x\n",status[0],status[1],status[2],status[3]);
		//大端模式，即高字节存放在低地址
		/*
				V5.30开始的软件版本:
		Flag 15 out of range 如果0x0A浓度小于-10%FS，或 0x0A浓度>FS+10%FS则值为“1” 
		*/
		if(SHOW_SEND_CMD)
		{
		    rt_kprintf("status[%d]:%x\n",0,status[0]);
				rt_kprintf("status[%d]:%x\n",1,status[1]);
				rt_kprintf("status[%d]:%x\n",2,status[2]);
				rt_kprintf("status[%d]:%x\n",3,status[3]);
		}
		
    if(status[0] & 0x8)
		{
				ir_obj->obtained_val.is_out_of_range = RT_TRUE;
			  //rt_kprintf("%s is out of range!\n",ir_obj->dev_name);
		}
		else
		{
				ir_obj->obtained_val.is_out_of_range = RT_FALSE;
			  //rt_kprintf("%s is not out of range!\n",ir_obj->dev_name);
		}
		ir_obj->obtained_val.start_up_sta = (status[2]==0xe)?RT_TRUE:RT_FALSE;
		ir_obj->obtained_val.warm_up_sta = (status[3]==0x2)?RT_TRUE:RT_FALSE;
}


void warn_level_process(void *obj)
{
		rt_kprintf("status_get\n");
}

void fac_reset(void *obj)
{
			struct IR_tag * ir_obj = (struct IR_tag *)obj;
	    ir_obj->obtained_val.sensor_reset_to_fac_sta = RT_TRUE;
	    rt_kprintf("factory reset complete!\n");
}

/*命令<-->函数表---用于根据命令类型处理相应的响应数据*/
ops_on_cmd_t func_on_cmd_table[] = 
{
	  {NO_NE,                           NULL},
		{MODBUS_ADD_RW,                   modbus_addr_process},
		{DEVICE_TYPE_R,                   device_type_get},
		{SOFTWARE_VER_R,                  software_version_get},
		{DEVICE_UNIQUE_NO_R,              device_unique_id_get},
  	{MOD_R,                           mod_value_get},
	  {CONCENTRATION_R,                 gas_concentration_get},
		{T_MODULE_R,                      t_MODULE_get},
    {IR_4TAGNUE_R,                    IR_4TAGNUE_read_process},
		{IR_4TAGNUE_W,                    IR_4TAGNUE_write_process},
    {STATUSFLAG_R,                    status_get},
		{REG_ADD_FRACTION_R,              fraction_unit_get}, 
		{AUTO_DEVICE_ADD_CHECK,           auto_device_add_check},
		{REG_ADD_SPAN_GAS_READING_R,      span_gas_reading_process},	  
    {REG_ADD_SPAN_GAS_READING_W,      ir_span_cal_process},
		{FACTORY_DEFAULT_ZERO_SETTING_R,  fac_zero_point_get},
    {FACTORY_DEFAULT_SPAN_SETTING_R,  fac_span_point_get},
		{REG_CONTROL_DATA_W,              fac_reset},
		{REG_PREHEAT_STA_R,               preheat_status_get},
};



/*命令发送后得到的响应数据处理--根据命令类型查表调用相应的处理函数处理响应数据*/
void response_data_process(cmd_type_t cmd_type,struct IR_tag * ir_obj)
{
			func_on_cmd_table[cmd_type].ops_on_cmd(ir_obj);
}
