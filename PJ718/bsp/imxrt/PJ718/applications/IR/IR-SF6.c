#include "IR-SF6.h"
#include "drv_uart.h"
#include "fsl_lpuart.h"
#include <string.h>
#include <stdio.h>
#include "LRC.h"
#include "IR_app.h"
#include "MainTask.h"
#include "io_pwm.h"
#include "./delay/core_delay.h" 
#include <math.h>
#include "parameter.h"
#include "io_control.h"
#include "public.h"
#include "data_process.h"
#include "rs232_protocol.h"

// ==================== 共享 UART8 资源 ====================
static rt_device_t shared_uart8_dev = RT_NULL;
static rt_sem_t shared_uart8_rx_sem = RT_NULL;
static rt_mutex_t g_ir_bus_lock = RT_NULL;

#define IR2_UART_NAME            "uart2"      /* 串口设备名称--1000ppm*/
#define IR1_UART_NAME            "uart8"      /* 串口设备名称--50ppm*/

/************************外部引用************************/
extern rt_bool_t get_measuring_sta(void);
extern float get_real_pipe_pressure(void);
extern float get_float_rate(void);
extern void restore_50ppm_zero_span_point_to_factory_setting(void);
extern void apply_tc1_setpoint(float setpoint);
extern void warmup_on_auto_zero_done(void);
extern lv_obj_t *ui_Spinner3;
/************************外部引用************************/
rt_mutex_t format_lock; 
 IR_Handler_t IR1_handler;
#ifdef IR2_ENABLE
 IR_Handler_t IR2_handler;
#endif
static ir_ops_t ir_ops;
static uint8_t ir_sf6_debug = 0;
static uint8_t ir_sf6_debug_raw = 0;
static uint8_t show_ir2_info=1;
static uint8_t show_ir1_info=1;
/* 主界面预热自动零点：成功后回 MAIN_PAGE，且不弹校准页 UI */
static uint8_t g_auto_zero_from_main = 0U;
static uint8_t g_zero_return_main = 0U;
static mval_t data;
MovingAverage moving_average_reading_ppm_data1;
MovingAverage moving_average_reading_ppm_data2;

/****************传感器数据对外接口函数*****************/

//设置sensor地址
void set_modbus_addr(struct IR_tag * ir_obj,uint8_t* addr)
{
	   if(ir_obj && addr)
		 {
				 ir_obj->device_add[0] = addr[0];
	       ir_obj->device_add[1] = addr[1];
		 }
}

//获取IR1传感器对象句柄
IR_Handler_t* get_ir1_handler(void)
{
		return &IR1_handler;
}

//获取IR2传感器对象句柄
IR_Handler_t* get_ir2_handler(void)
{
#ifdef IR2_ENABLE
		return &IR2_handler;
#else
		return RT_NULL;
#endif
}

//获取十进制满量程校准值
int32_t get_span_ref_dec(IR_Handler_t* obj)
{
		return obj->obtained_val.span_reading_dec;
}

/* 获取十进制气体浓度值(寄存器原值) */
int32_t get_gas_con_dec(IR_Handler_t* obj)
{
		return obj->obtained_val.gas_concentration_dec;
}

float get_fra_unit(IR_Handler_t* obj)
{
		return obj->obtained_val.fraction_unit;
}

//获取传感器类型
char* Get_sensor_type(IR_Handler_t* obj)
{
		return obj->obtained_val.device_type;
}

//获取传感器零点出厂值
char* Get_sensor_fac_zero_val(IR_Handler_t* obj)
{
		return obj->obtained_val.fac_zero_point;
}

//获取传感器满量程出厂值
char* Get_sensor_fac_span_val(IR_Handler_t* obj)
{
		return obj->obtained_val.fac_span_point;
}

//获取传感器唯一ID
char* Get_sensor_ID(IR_Handler_t* obj)
{
		return obj->obtained_val.unique_device_num;
}
//获取传感器固件版本
char* Get_sensor_ver(IR_Handler_t* obj)
{
		return obj->obtained_val.software_version;
}
//获取传感器单位系数
char* Get_sensor_fra_unit(IR_Handler_t* obj)
{
		return obj->obtained_val.fraction_unit_ch;
}

//获取气体浓度
char* Get_gas_con(IR_Handler_t* obj,uint8_t if_compensated)
{
	  float compesated_reading_val = 0.0f;
    float ppm_val = 0.0f;
	  static char buff[32] = {0};
		if(if_compensated)
		{
			  if(obj == &IR1_handler)
				{
					  //rt_kprintf("1.gasc:%s\n",obj->obtained_val.gas_concentration);
						ppm_val = safe_strtod(obj->obtained_val.gas_concentration,0.0);
						compesated_reading_val = (1000*ppm_val)/(1000+(0.35 - fabs(get_real_pipe_pressure())));
						snprintf(buff,sizeof(buff),"%.2f",compesated_reading_val);
						return buff;
				}
#ifdef IR2_ENABLE
				else if(obj == &IR2_handler)
				{
					  //rt_kprintf("2.gasc:%s\n",obj->obtained_val.gas_concentration);
						ppm_val = safe_strtod(obj->obtained_val.gas_concentration,0.0);
						compesated_reading_val = (1000*ppm_val)/(1000+(0.35 - fabs(get_real_pipe_pressure())));
						snprintf(buff,sizeof(buff),"%.1f",compesated_reading_val);
						return buff;
				}
#endif
		}
		else
		{
				return obj->obtained_val.gas_concentration;
		}
		return "N/A";
}

//获取零点强度值
char* Get_zero_strenght(IR_Handler_t* obj)
{
		return obj->obtained_val.IR_4tague;
}

//获取满量程校准值--DEC
char* Get_span_ref_dec(IR_Handler_t* obj)
{
		return obj->obtained_val.span_gas_reading_dec;
}

//获取满量程校准值--HEX
char* Get_span_ref_hex(IR_Handler_t* obj)
{
		return obj->obtained_val.span_gas_reading;
}

//获取零点校准状态
rt_bool_t Get_zero_cal_sta(IR_Handler_t* obj)
{
		return obj->obtained_val.zero_cal_sta;
}

rt_bool_t Get_zero_cal_flag(IR_Handler_t* obj)
{
		return obj->obtained_val.zero_cal_flag;
}


//设置零点校准状态
void Set_zero_cal_sta(IR_Handler_t* obj,rt_bool_t sta)
{
		  obj->obtained_val.zero_cal_sta = sta;
}

//设置出厂校准初始化状态
void set_reset_fac_sta(IR_Handler_t* obj,rt_bool_t sta)
{
			obj->obtained_val.sensor_reset_to_fac_sta = sta;
}

//设置恢复出厂标志位
void set_reset_fac_flag(IR_Handler_t* obj,rt_bool_t flag)
{
		  obj->obtained_val.sensor_reset_to_fac_flag = flag;
}


void Set_zero_cal_flag(IR_Handler_t* obj,rt_bool_t sta)
{
		  obj->obtained_val.zero_cal_flag = sta;
}

void set_auto_zero_from_main(uint8_t on)
{
		g_auto_zero_from_main = (on != 0U) ? 1U : 0U;
		if (on != 0U)
		{
				g_zero_return_main = 1U;
		}
}

uint8_t get_auto_zero_from_main(void)
{
		return g_auto_zero_from_main;
}

//获取满量程校准状态
rt_bool_t Get_span_cal_sta(IR_Handler_t* obj)
{
		return obj->obtained_val.span_cal_sta;
}

rt_bool_t Get_span_cal_flag(IR_Handler_t* obj)
{
		return obj->obtained_val.span_cal_flag;
}


//获取满量程校准状态
void Set_span_cal_sta(IR_Handler_t* obj,rt_bool_t sta)
{
		  obj->obtained_val.span_cal_sta = sta;
}

void Set_span_cal_flag(IR_Handler_t* obj,rt_bool_t sta)
{
		  obj->obtained_val.span_cal_flag = sta;
}

//设置操作页面
void set_ir_ops(opt_t val)
{
		ir_ops.ops = val;
}

//清除峰值
void clear_peak(void)
{
	  switch(get_unit())
		{
			 case PPM:
				        ir_ops.temp_ppm = 0.0f;
			          data.peak_reading = 0.0f;
			          
								break;
			 case CCPERS:
				        ir_ops.peak_cc  = 0.0f;
			          data.peak_reading = 0.0f;
				        break;
			 case GMPERYR:
				        ir_ops.peak_gm  = 0.0f;
			          data.peak_reading = 0.0f;
								break;
			 default:
								break;
		}
		 
}

//获取传感器温度
char* Get_sensor_temperature(IR_Handler_t* obj)
{
		return obj->obtained_val.T_Modual_val;
}


char* get_gas_con_hex(IR_Handler_t*obj)
{
	return obj->obtained_val.gas_con_hex;
}

//获取操作页面
opt_t get_ir_ops(void)
{
		return ir_ops.ops;
}


//获取恢复出厂设置状态
rt_bool_t get_reset_fac_sta(IR_Handler_t* obj)
{
		return obj->obtained_val.sensor_reset_to_fac_sta;
}


//获取恢复出厂设置标志位
rt_bool_t get_reset_fac_flag(IR_Handler_t* obj)
{
	   return obj->obtained_val.sensor_reset_to_fac_flag;
}

//获取50ppm传感器启动状态
rt_bool_t get_ir50ppm_startup_sta(void)
{
			return IR1_handler.obtained_val.start_up_sta;
}

//获取1000ppm传感器启动状态
rt_bool_t get_ir1000ppm_startup_sta(void)
{
#ifdef IR2_ENABLE
			return IR2_handler.obtained_val.start_up_sta;
#else
			return RT_FALSE;
#endif
}

//获取50ppm传感器加热状态
rt_bool_t get_ir50ppm_warm_up_sta(void)
{
			return IR1_handler.obtained_val.warm_up_sta;
}

//获取1000ppm传感器加热状态
rt_bool_t get_ir1000ppm_warm_up_sta(void)
{
#ifdef IR2_ENABLE
			return IR2_handler.obtained_val.warm_up_sta;
#else
			return RT_FALSE;
#endif
}

//获取传感器测量状态
rt_bool_t get_ir_measure_sta(void)
{
		return ir_ops.measure_sta;
}

//设置传感器测量状态
void set_ir_measure_sta(rt_bool_t sta)
{
		ir_ops.measure_sta = sta;
}


//获取用户数据
char* get_user_data(void)
{
		return ir_ops.user_data;
}

//设置用户数据
void set_user_data(char*data)
{
	  memset(ir_ops.user_data,0,sizeof(ir_ops.user_data));
		strcpy(ir_ops.user_data,data);
}

//获取量程类型
range_type_t get_range_type(void)
{
		return ir_ops.range_type;
}

//设置量程类型
void set_range_type(range_type_t val)
{
		ir_ops.range_type = val;
}

//设置50ppm传感器是否超量程 
void set_sta_50ppm(rt_bool_t val)
{
		ir_ops.sta_50ppm = val;
}

//设置1000ppm传感器是否超量程 
void set_sta_1000ppm(rt_bool_t val)
{
		ir_ops.sta_1000ppm = val;
}

//获取50ppm传感器是否超量程
rt_bool_t get_sta_50ppm(void)
{
		return ir_ops.sta_50ppm;
}

//获取1000ppm传感器是否超量程
rt_bool_t get_sta_1000ppm(void)
{
		return ir_ops.sta_1000ppm;
}

//获取50ppm传感器在线状态
rt_bool_t is_50ppm_sensor_exist(void)
{
		return IR1_handler.is_IR_exist;
}

//获取1000ppm传感器在线状态
rt_bool_t is_1000ppm_sensor_exist(void)
{
#ifdef IR2_ENABLE
		return IR2_handler.is_IR_exist;
#else
		return RT_FALSE;
#endif
}

//峰值复位
void reset_peak_reading(uint8_t unit)
{
	            clear_peak();
		          switch(unit)
							{
									case PPM:
									          {
															strcpy(data.ppm_peak,"0.00");
													  }
													  break;
									case GMPERYR:
									          {
														  strcpy(data.gm_peak,"0.00");
														}
										        break;
									case CCPERS:
									          {
														  strcpy(data.cc_peak,"0.00");
									          }
										        break;
								  default:break;
							}
}


float generate_random_float_range(float min,float max) 
{
	   
    // 生成min到max之间的浮点数随机数
    return min + (float)rand() / ((float)RAND_MAX / (max - min));
}

static uint8_t random_flag = 0;
void use_random_data(void)
{
		random_flag = 1;
}
MSH_CMD_EXPORT(use_random_data,use_random_data);


void use_read_data(void)
{
		random_flag = 0;
}
MSH_CMD_EXPORT(use_read_data,use_random_data);


extern float  correction_50_ppm_data[8][2];
/*获取当前气体浓度--大小量程根据传感器是否超量程自动切换*/
mval_t* get_auto_gas_reading(rt_bool_t compensated_flag,uint8_t unit)
{
	    static double correctted_reading;
	    static double gy_val;
	    static double cc_val;
	    static double gram_array[25];
	    static double cc_array[25];
	    static uint8_t i=0,j=0;
			static uint16_t cnt1;
	    static double temp_gram;
	    static double compesated_reading_val = 0.0;
		  static double ppm_val = 0.0;
			static char buff[32] = {0};
			static double mlpers =0.0;
      static double cc=0.0;
      char val_temp[32] = {0};
			IR_Handler_t* ir_obj;

			/* 默认 IR1，避免双超量程时 ir_obj 未赋值导致主界面无数值 */
			ir_obj = &IR1_handler;
			ir_obj->range = 50;
			if(!get_sta_50ppm())
			{
					ir_obj = &IR1_handler;
				  ir_obj->range = 50;
			}
#ifdef IR2_ENABLE
			else if(!get_sta_1000ppm())
			{
					ir_obj = &IR2_handler;
				  ir_obj->range = 1000;
			}
			else
			{
					ir_obj = &IR2_handler;
					ir_obj->range = 1000;
			}
#endif
	    if(compensated_flag)
		  {
						  switch(unit)
							{
									case PPM:
									         {
														  memset(data.Unit,0,sizeof(data.Unit));
															memset(data.Gas_con,0,sizeof(data.Gas_con));
															memset(data.Peak,0,sizeof(data.Peak));
															strncpy(data.Unit,"ppm   ",strlen("ppm   "));
														  //rt_kprintf("3.gasc:%s\n",ir_obj->obtained_val.gas_concentration);
														  ppm_val = safe_strtod(ir_obj->obtained_val.gas_concentration,0.0); 
														  //消除背景气--单击一次开关机键记录当前背景气
															if(get_btn_down())
															{
																	set_btn_down(RT_FALSE);
																	data.m_bg_gas = ppm_val;
																  data.bgas_sta = RT_TRUE;
															}
															if(ppm_val >= data.m_bg_gas)
														  {
															   ppm_val -= data.m_bg_gas;
															}
															if(get_bgas_sta())
															{
																	data.m_bg_gas = 0.0;
																  data.bgas_sta = RT_FALSE;
															}
															compesated_reading_val = (1000*ppm_val)/(1000+(0.35 - fabs(get_real_pipe_pressure())));
															memset(data.ppm_compenstated_peak,0,sizeof(data.ppm_compenstated_peak));
															snprintf(data.ppm_compenstated_peak,sizeof(data.ppm_compenstated_peak),"%.2f",compesated_reading_val);									
															memset(buff,0,sizeof(buff));
															snprintf(buff,sizeof(buff),"%.2f",compesated_reading_val);
															//峰值记录
															if(compesated_reading_val > ir_ops.temp_ppm)
															{
																	ir_ops.temp_ppm = compesated_reading_val;
																	ir_ops.peak_ppm = ir_ops.temp_ppm;
																	snprintf(data.ppm_compenstated_peak,sizeof(data.ppm_compenstated_peak),"%.2f",ir_ops.peak_ppm);
															}
															strncpy(data.Peak,data.ppm_compenstated_peak,strlen(data.ppm_compenstated_peak));
															strncpy(data.Gas_con,buff,strlen(buff));
													  }
													  break;
									case GMPERYR:
									          {
															memset(data.Unit,0,sizeof(data.Unit));
															memset(data.Gas_con,0,sizeof(data.Gas_con));
															memset(data.Peak,0,sizeof(data.Peak));
															strncpy(data.Unit,"g/y   ",strlen("g/y   "));
															gy_val = safe_strtod(ir_obj->obtained_val.gas_concentration,0.0);
															
															//消除背景气--单击一次开关机键记录当前背景气
															if(get_btn_down())
															{
																	set_btn_down(RT_FALSE);
																	data.m_bg_gas = gy_val;
																  data.bgas_sta = RT_TRUE;
															}
															if(gy_val >= data.m_bg_gas)
														  {
															   gy_val -= data.m_bg_gas;
															}
															if(get_bgas_sta())
															{
																	data.m_bg_gas = 0.0;
																  data.bgas_sta = RT_FALSE;
															}
															//A3/1000000/60*200*10000000
															mlpers = gy_val/1000000.0f/60.0f*(get_float_rate()*1000.0f)*10000000.0f;
															//B3/10000000*146*31536000/24500
															temp_gram = mlpers / 10000000.0f * 146.0f * 31536000.0f/24500.0f;
															
															gram_array[i] = temp_gram;
															i++;
															if(i>=20)
															{
																	i=0;
																	ir_ops.temp_gm = calculateAverage(gram_array,20);
																	if(ir_ops.temp_gm > ir_ops.peak_gm)
																	{
																			ir_ops.peak_gm = ir_ops.temp_gm;
																			snprintf(data.gm_peak,sizeof(data.gm_peak),"%.2f",ir_ops.peak_gm);
																	}
																	snprintf(data.gm_gas_con,sizeof(data.gm_gas_con),"%.2f",ir_ops.temp_gm);
																	strncpy(data.Peak,data.gm_peak,strlen(data.gm_peak));
																	strncpy(data.Gas_con,data.gm_gas_con,strlen(data.gm_gas_con));
															}
														}
										        break;
									case CCPERS:
									         {
														  //(cc/s) = (L/min) * 1000 / 60    (*)
															//(L/min) = (cc/s) * 60 / 1000    (x)
														  memset(data.Unit,0,sizeof(data.Unit));
															memset(data.Gas_con,0,sizeof(data.Gas_con));
															memset(data.Peak,0,sizeof(data.Peak));
															strncpy(data.Unit,"cc/s  ",strlen("cc/s  "));
														  cc_val = safe_strtod(ir_obj->obtained_val.gas_concentration,0.0);
														  //消除背景气--单击一次开关机键记录当前背景气
															if(get_btn_down())
															{
																	set_btn_down(RT_FALSE);
																	data.m_bg_gas = cc_val;
																  data.bgas_sta = RT_TRUE;
															}
															if(cc_val >= data.m_bg_gas)
														  {
															   cc_val -= data.m_bg_gas;
															}
															if(get_bgas_sta())
															{
																	data.m_bg_gas = 0.0;
																  data.bgas_sta = RT_FALSE;
															}
															compesated_reading_val = (1000*cc_val)/(1000+(0.35 - fabs(get_real_pipe_pressure())));
															cc = compesated_reading_val*get_float_rate() * 1000.0f / 60.0f;
															cc_array[j] = cc;
															j++;
															if(j>=15)
															{
																	j=0;
																	ir_ops.temp_cc = calculateAverage(cc_array,20);
																	if(ir_ops.temp_cc*1e6 > ir_ops.peak_cc*1e6)
																	{
																			ir_ops.peak_cc = ir_ops.temp_cc;
																			snprintf(data.cc_peak,sizeof(data.cc_peak),"%.2E",ir_ops.peak_cc);
																	}
																	snprintf(data.cc_gas_con,sizeof(data.cc_gas_con),"%.2E",ir_ops.temp_cc);
																	strncpy(data.Peak,data.cc_peak,strlen(data.cc_peak));
																	strncpy(data.Gas_con,data.cc_gas_con,strlen(data.cc_gas_con));
															}														 
									          }
										        break;
								}
						  data.rang = ir_obj->range;
						  return &data;
		  }
	    else
		  {
					switch(unit)
					{
							//ppm
							case PPM:
											 memset(data.Unit,0,sizeof(data.Unit));
											 memset(data.Gas_con,0,sizeof(data.Gas_con));
											 memset(data.ppm_gas_con,0,sizeof(data.gm_gas_con));
											 memset(data.Peak,0,sizeof(data.Peak));
							         strcpy(data.ppm_gas_con,ir_obj->obtained_val.gas_concentration);
											 strcpy(data.Unit,"ppm");
							         if(get_right_key_press_sta() == 1)
											 {
													set_right_key_press_sta(0);
													/*区间零点校准处理*/
										/*		 
													if (get_ir1_handler()->obtained_val.correted_raw_data < correction_50_ppm_data[1][1]) //qin 260316
													{	
														correction_50_ppm_data[0][1] = get_ir1_handler()->obtained_val.correted_raw_data;
													}
											*/
											{
											int ret = rs232_query("TC1", "TCACTTEMP", val_temp, sizeof(val_temp), 500);

													/* TEC setpoint still follows TC1 actual temperature. */
													if (ret > 0)
													{
															float tc_temp = (float)atof(val_temp);
													if ((tc_temp > -10.0f) && (tc_temp < 80.0f))
													{
															float ir_zero = get_ir1_handler()->obtained_val.module_Temp;
															if (fabsf(tc_temp) > 0.01f)
															{
																	set_temp_at_zering(tc_temp);
															}
															if ((ir_zero > -10.0f) && (ir_zero < 80.0f) &&
															    (fabsf(ir_zero) > 0.01f))
															{
																	set_ir_temp_at_zering(ir_zero);
															}
															apply_tc1_setpoint(tc_temp);
															}
													}
											}
													set_ppm_reading_at_zeroing(atof(data.ppm_gas_con));
											 }
											 /* 主界面独立轮询零点校准结果：优先 sta 成功 */
											 if(Get_zero_cal_flag(get_ir1_handler()))
											 {
													if(Get_zero_cal_sta(get_ir1_handler()))
													{
															cnt1 = 0;
															Set_zero_cal_flag(get_ir1_handler(),RT_FALSE);
															Set_zero_cal_sta(get_ir1_handler(), RT_FALSE);
															if (get_auto_zero_from_main() == 0U)
															{
																	lv_msgbox(_("zero_cal_ok"));
															}
															else
															{
																	rt_kprintf("Warmup auto zero OK\n");
																	set_auto_zero_from_main(0U);
																	warmup_on_auto_zero_done();
															}
															if (ui_Spinner3 != RT_NULL)
															{
																	lv_obj_add_flag(ui_Spinner3,LV_OBJ_FLAG_HIDDEN);
															}
													}
													else
													{
															cnt1++;
															if(cnt1 >= 60)
															{
																	cnt1 = 0;
																	Set_zero_cal_flag(get_ir1_handler(),RT_FALSE);
																	Set_zero_cal_sta(get_ir1_handler(), RT_FALSE);
																	switch (get_auto_zero_from_main())
																	{
																		case 0U:
																			break;
																		default:
																			rt_kprintf("Warmup auto zero fail/timeout\n");
																			set_auto_zero_from_main(0U);
																			warmup_on_auto_zero_done();
																			break;
																	}
																	if (ui_Spinner3 != RT_NULL)
																	{
																			lv_obj_add_flag(ui_Spinner3,LV_OBJ_FLAG_HIDDEN);
																	}
															}
													}
											 }
											 //rt_kprintf("raw ppm reading:%.2f\n",safe_strtod(data.ppm_gas_con,0.0));
							         if(get_50ppm_correction_read_sta()==0) //正确读取后台设定的修正参数就开始修正
											 {
                            //rt_kprintf("5.gasc:%s\n",data.ppm_gas_con); 
														data.gas_con_ppm = measurement_correction(safe_strtod(data.ppm_gas_con,0.0));
													  //rt_kprintf("correction ppm reading:%.2f\n",data.gas_con_ppm);
												    
											 }
											 else //否则使用原始数据
											 {
												    //rt_kprintf("6.gasc:%s\n",data.ppm_gas_con); 
														data.gas_con_ppm = safe_strtod(data.ppm_gas_con,0.0);
											 }
									   if (ir_obj == get_ir1_handler())
									   {
												float correction_temp;
												float zero_temp;
												float correction_k;

												if (get_ir_temp_correction() != 0U)
												{
														correction_temp = get_ir1_handler()->obtained_val.module_Temp;
														zero_temp = get_ir_temp_at_zering();
														correction_k = get_ir_temp_coeffi();
												}
												else if (rs232_query("TC1", "TCACTTEMP", val_temp, sizeof(val_temp), 500) > 0)
												{
														correction_temp = (float)atof(val_temp);
														set_current_temp(correction_temp);
														zero_temp = get_temp_at_zering();
														correction_k = get_temp_coeffi();
												}
												else
												{
														correction_temp = get_current_temp();
														zero_temp = get_temp_at_zering();
														correction_k = get_temp_coeffi();
												}
												if ((correction_temp > -10.0f) && (correction_temp < 80.0f) &&
												    (fabsf(correction_temp) > 0.01f) && (fabsf(zero_temp) > 0.01f))
												{
														data.gas_con_ppm = (correction_temp - zero_temp) *
														                   correction_k + data.gas_con_ppm;
														}
									   }
											 data.con_res = data.gas_con_ppm;
											 //单击一次右键记录当前背景气
											 if(get_btn_down())
											 {
														set_btn_down(RT_FALSE);
												   if(data.con_res>=0.0f)  //避免背景气显示负数
														{
																data.m_bg_gas = data.con_res;
														}
														else
														{
																data.m_bg_gas = 0.0f;
														}
														data.bgas_sta = RT_TRUE;
											 }
											 //再点击一次右键---清除背景气
											 if(get_bgas_sta())
											 {
														data.m_bg_gas = 0.0;
														data.bgas_sta = RT_FALSE;
														set_clear_bgas(RT_FALSE);
											 }

											 if(data.con_res >= data.m_bg_gas)
											 {
												   //data.m_bg_gas += 0.1;						//20260605csm 有背景气体时，将背景气增加0.1，给con_gas自减，抑制波动
													 data.con_res -= data.m_bg_gas;
												   data.con_res_2 = data.con_res;
											 }
											 else if(data.con_res < data.m_bg_gas) //+ 0.2)			//20260605csm 没有背景气体时，m_bg_gas = 0， 所以当con_gas < 0.2时，就立即等于0
											 {
												  data.con_res_2 = data.con_res;
													data.con_res  = 0.0;
											 }

											 //峰值记录
											 if( data.con_res > ir_ops.temp_ppm)
											 {
														ir_ops.temp_ppm =  data.con_res;
														snprintf(data.ppm_peak,sizeof(data.ppm_peak),"%f",ir_ops.temp_ppm);
											 }
											 data.peak_reading = ir_ops.temp_ppm;
											 break;
							// g/y
							case GMPERYR:
												 memset(data.Unit,0,sizeof(data.Unit));
												 memset(data.Gas_con,0,sizeof(data.Gas_con));
												 memset(data.ppm_gas_con,0,sizeof(data.gm_gas_con));
												 memset(data.Peak,0,sizeof(data.Peak));
												 strncpy(data.Unit,"g/y  ",strlen("g/y  "));
							           
												 strcpy(data.gm_gas_con,ir_obj->obtained_val.gas_concentration);
							           
												 correctted_reading = measurement_correction(safe_strtod(data.gm_gas_con,0.0));
												 //rt_kprintf("correctted_reading:%.2f\n",correctted_reading);
												 //rt_kprintf("get_float_rate:%.2f\n",get_float_rate());
												 cc = (correctted_reading / 1000000.0f) * (get_float_rate() *1000.0f / 60.0f);
												 //rt_kprintf("cc:%.2f\n",cc);
												 temp_gram = (cc* 146.0f * 31536000.0f) / ( 24500.0f);
												 //rt_kprintf("temp_gram:%.2f\n",temp_gram);
												 gram_array[i] = temp_gram;
												 i++;
												 if(i>=30)
												 {
														i=0;
														ir_ops.temp_gm = calculateAverage(gram_array,25);
														//rt_kprintf("ir_ops.temp_gm:%.2f\n",ir_ops.temp_gm);
														
														data.gas_con_gm = ir_ops.temp_gm;
														data.con_res=data.gas_con_gm;
														
														//消除背景气--单击一次开关机键记录当前背景气
														if(get_btn_down())
														{
																set_btn_down(RT_FALSE);
															if(data.con_res > 0.0f)		//背景气需屏蔽负值
															{
																data.m_bg_gas = data.con_res;
															}
															else
															{
																data.m_bg_gas = 0.0f;
															}
																data.bgas_sta = RT_TRUE;
														}
														if(data.con_res >= data.m_bg_gas)
														{
															 data.con_res -= data.m_bg_gas;
														}
														else if(data.con_res < data.m_bg_gas)
														{
																data.con_res  = 0.0;
														}
														if(get_bgas_sta())
														{
																data.m_bg_gas = 0.0;
																data.bgas_sta = RT_FALSE;
																set_clear_bgas(RT_FALSE);
														}
														//strcpy(data.Peak,data.gm_peak);
														if(data.con_res > ir_ops.peak_gm)	//峰值判断放在最后
														{
																ir_ops.peak_gm = data.con_res;
																snprintf(data.gm_peak,sizeof(data.gm_peak),"%f",ir_ops.peak_gm);
														}
														data.peak_reading = ir_ops.peak_gm;
												 }
												 break;
							// cc/s
							case CCPERS:
												//(cc/s) = (L/min) * 1000 / 60    (*)60E-3
												//(L/min) = (cc/s) * 60 / 1000    (x)
												memset(data.Unit,0,sizeof(data.Unit));
												memset(data.Gas_con,0,sizeof(data.Gas_con));
												memset(data.ppm_gas_con,0,sizeof(data.gm_gas_con));
												memset(data.Peak,0,sizeof(data.Peak));
												strncpy(data.Unit,"cc/s",strlen("cc/s"));
							          
												correctted_reading = measurement_correction(safe_strtod(ir_obj->obtained_val.gas_concentration,0.0)); 
												cc = (correctted_reading / 1000000.0) * (get_float_rate()*1000.0 / 60.0f);
												cc_array[j] = cc;
												j++;
												if(j>=30)
												{
														j=0;
														ir_ops.temp_cc = calculateAverage(cc_array,25);
														
														data.gas_con_cc = ir_ops.temp_cc;
														//snprintf(data.Peak,sizeof(data.Peak),"%f",ir_ops.peak_cc);
														data.con_res = data.gas_con_cc;
														
														//消除背景气--单击一次开关机键记录当前背景气
														if(get_btn_down())
														{
																set_btn_down(RT_FALSE);
															if(data.con_res > 0.0f)  //背景气需屏蔽负值
															{
																data.m_bg_gas = data.con_res;
															}
															else
															{
																data.m_bg_gas = 0.0f;
															}
																data.bgas_sta = RT_TRUE;
														}
														if(data.con_res >= data.m_bg_gas)
														{
															 data.con_res -= data.m_bg_gas;
														}
														else if(data.con_res < data.m_bg_gas)
														{
																data.con_res  = 0.0;
														}
														if(get_bgas_sta())
														{
																data.m_bg_gas = 0.0;
																data.bgas_sta = RT_FALSE;
																set_clear_bgas(RT_FALSE);
														}
														if(data.con_res > ir_ops.peak_cc)	//峰值要用最后的data.con_res判断
														{
																ir_ops.peak_cc = data.con_res;
																snprintf(data.cc_peak,sizeof(data.cc_peak),"%f",ir_ops.peak_cc);
														}
														data.peak_reading = ir_ops.peak_cc;
												}
												break;
					}
					data.rang = ir_obj->range;
					return &data;
			}
		  return NULL; 
}

//单位
char* get_sf6_unit(void)
{
			if(IR1_handler.is_IR_exist && !get_sta_50ppm())
			{
				  if(rt_strlen(IR1_handler.obtained_val.gas_conc_ch)==0)
					{
							strcpy(IR1_handler.obtained_val.gas_conc_ch,"ppm");
					}
			    return IR1_handler.obtained_val.gas_conc_ch;
			}
#ifdef IR2_ENABLE
			else if (IR2_handler.is_IR_exist && !get_sta_1000ppm())
			{
				  if(rt_strlen(IR2_handler.obtained_val.gas_conc_ch)==0)
					{
							strcpy(IR2_handler.obtained_val.gas_conc_ch,"ppm");
					}
			    return IR2_handler.obtained_val.gas_conc_ch;
			}
#endif
			return "N/A";
}
/*********************************************************************************/

//IR操作全局控制变量初始化
void ir_ops_init(void)
{
	  ir_ops.measure_sta = RT_FALSE;
	  ir_ops.range_type = _50_PPM;
	  ir_ops.sta_1000ppm = RT_FALSE;
	  ir_ops.sta_50ppm = RT_FALSE;
	  ir_ops.temp_ppm = -0.1f;
	  ir_ops.peak_ppm = -0.1f;
	  ir_ops.peak_cc = 0.0f;
	  ir_ops.peak_gm = 0.0f;
	  ir_ops.temp_gm = 0.0f;
	  ir_ops.ops = MAIN_PAGE;
	  memset(ir_ops.user_data,0,sizeof(ir_ops.user_data));
	  memset(ir_ops.peak_buff,0,sizeof(ir_ops.peak_buff));
	  //打开传感器供电
	  rt_pin_mode(_50PPM_HEAT_PIN,PIN_MODE_OUTPUT);    
    rt_pin_mode(_12V_ONOFF_PIN,PIN_MODE_OUTPUT); 	
	  rt_pin_write(_50PPM_HEAT_PIN,1); 
	  rt_pin_write(_12V_ONOFF_PIN,1); 
}



/* 每收到一个字节产生一次中断并释放信号量通知任务接受 */
static rt_err_t ir1_uart_input(rt_device_t dev, rt_size_t size)
{
	  if(!IR1_handler.rx_sem)
		{
		   return RT_ERROR;
		}
    rt_sem_release(IR1_handler.rx_sem);
    return RT_EOK;
}

/* 每收到一个字节产生一次中断并释放信号量通知任务接受 */
#ifdef IR2_ENABLE
static rt_err_t ir2_uart_input(rt_device_t dev, rt_size_t size)
{
	  if(!IR2_handler.rx_sem)
		{
		   return RT_ERROR;
		}
    rt_sem_release(IR2_handler.rx_sem);
    return RT_EOK;
}
#endif


/*
ir1发送数据
*/
int ir1_send(char *buf, int len)
{
	  rt_size_t send_len = 0;
	  while(send_len != len)
		{
			//发送数据
			send_len = rt_device_write(IR1_handler.serial_ir, 0, buf, len);
		}
    return send_len;
}

/*
ir2发送数据
*/
#ifdef IR2_ENABLE
int ir2_send(char *buf, int len)
{
	  rt_size_t send_len = 0;
	  while(send_len != len)
		{
			//发送数据
			send_len = rt_device_write(IR2_handler.serial_ir, 0, buf, len);
		}
    return send_len;
}
#endif



int ir_shared_send(char *buf, int len)
{
		rt_size_t send_len = 0;
	  while(send_len != len)
		{
			//发送数据
			send_len = rt_device_write(shared_uart8_dev, 0, buf, len);
		}
    return send_len;
}


/* 统一串口接收回调（共享信号量） */
static rt_err_t uart8_common_input(rt_device_t dev, rt_size_t size)
{
    if (shared_uart8_rx_sem)
        rt_sem_release(shared_uart8_rx_sem);
    return RT_EOK;
}

/*
初始化红外传感器对象句柄
*/
static void IR_Handler_init(struct IR_tag *obj,int(*ir_send)(char*,int),rt_err_t (*ir_uart_input)(rt_device_t dev, rt_size_t size),char*dev_name,char* ppm)
{
	   if(obj==RT_NULL) return;
	   obj->obtained_val.gas_concentration_dec = 0;
	   obj->is_IR_exist = 0;
	   obj->temp_reading = 0.0f;
	   obj->compare_reading = 0.0f;
	   obj->time_out = 0;
	   obj->minus_less_cnt = 0;
	   obj->err_type = E_OK;
		 obj->cal_lrc[0] = 0;
		 obj->cal_lrc[1] = 0;
	   obj->cmd_type = NO_NE;
	   obj->num_of_response_byte = 0;
	   obj->get_lrc = Cal_LRC;
	   obj->flag_sw=1;
	   obj->echo_flag = RT_FALSE;
	   obj->obtained_val.uint_fra = -1;
	   obj->obtained_val.zero_cal_flag = RT_FALSE;
	   obj->obtained_val.span_cal_flag = RT_FALSE;
	   obj->auto_device_find_flag = RT_FALSE;
     obj->is_lrc_right = Is_LRC_Correct;
	   obj->is_add_right = Is_ADD_Correct; 
	   obj->ir_send = ir_send;
	   obj->ir_uart_input = ir_uart_input;
	   obj->obtained_val.zero_cal_sta = RT_FALSE;
	   obj->obtained_val.span_cal_sta = RT_FALSE;
		 obj->index = 0;
		 obj->obtained_val.sensor_raw_data_array_index =0;
		 obj->obtained_val.median_filtered_data_array_index =0;
		 memset(obj->gas_reading_array,0.0,10);
	   memset(obj->cal_lrc,0,2);
     memset(obj->obtained_val.zero_point_raw_data_array,0,sizeof(obj->obtained_val.zero_point_raw_data_array));
	   strcpy(obj->obtained_val.T_Modual_val,"0.0");
	   strcpy(obj->obtained_val.gas_concentration,"0.00");
	   memset(obj->obtained_val.span_gas_reading_dec,0,sizeof(obj->obtained_val.span_gas_reading_dec));
     memset(obj->obtained_val.span_gas_reading,0,sizeof(obj->obtained_val.span_gas_reading));
	   memset(obj->send_ir_cmd,0,18); 
		 memset(obj->obtained_val.sensor_raw_data_array,0,sizeof(obj->obtained_val.sensor_raw_data_array)); 
		 memset(obj->obtained_val.median_filtered_data_array,0,sizeof(obj->obtained_val.median_filtered_data_array)); 
	   memset(obj->response_data,0,RESPONSE_DATA_BUFFER_SIZE);
		 memset(obj->response_raw_data,0,RESPONSE_DATA_BUFFER_SIZE);
		 strcpy(obj->dev_name,ppm);

		 if(rt_strstr(ppm,"50")) obj->sensor_type = 50;
		 else if(rt_strstr(ppm,"1000")) obj->sensor_type = 1000;
	  //双传感器共享UART8 串口

		// 判断是否为 uart8（共享串口）
		if (strcmp(dev_name, "uart8") == 0) 
		{
				// ★ 共享串口：使用统一的信号量和设备
				if (shared_uart8_rx_sem == RT_NULL) 
				{
						shared_uart8_rx_sem = rt_sem_create("uart8_rx", 0, RT_IPC_FLAG_FIFO);
						if (shared_uart8_rx_sem == RT_NULL)
								rt_kprintf("uart8_rx_sem create failed!\n");
				}
				obj->rx_sem = shared_uart8_rx_sem;

				if (shared_uart8_dev == RT_NULL) 
				{
						shared_uart8_dev = rt_device_find(dev_name);
						if (!shared_uart8_dev) {
								rt_kprintf("find %s failed!\n", dev_name);
								while(1) rt_thread_mdelay(700);
						}
						rt_device_open(shared_uart8_dev, RT_DEVICE_OFLAG_RDWR | RT_DEVICE_FLAG_INT_RX);
						rt_device_set_rx_indicate(shared_uart8_dev,ir_uart_input );
						rt_kprintf("Found and opened %s\n", dev_name);
				}
				//50,1000分别会用到
				obj->serial_ir = shared_uart8_dev;
		} 
		#if 0
		else 
		{
				// 其他串口（保留原逻辑）
				obj->rx_sem = rt_sem_create("obj->rx_sem", 0, RT_IPC_FLAG_FIFO);
				if(obj->rx_sem) rt_kprintf("%s rx_sem created!\n", obj->dev_name);
				obj->serial_ir = rt_device_find(dev_name);
				if (!obj->serial_ir) {
						rt_kprintf("find %s failed!\n", dev_name);
						while(1) rt_thread_mdelay(700);
				}
				rt_device_open(obj->serial_ir, RT_DEVICE_OFLAG_RDWR | RT_DEVICE_FLAG_INT_RX);
				rt_device_set_rx_indicate(obj->serial_ir, obj->ir_uart_input);
		}
		#endif  
		
  
    
    obj->valid_sample_count = 0;
    memset(obj->temp_filter_buf, 0, sizeof(obj->temp_filter_buf));
    memset(obj->obtained_val.sensor_raw_data_array, 0, sizeof(obj->obtained_val.sensor_raw_data_array));
    memset(obj->obtained_val.median_filtered_data_array, 0, sizeof(obj->obtained_val.median_filtered_data_array));
    obj->Filt.FirstInit = 1U;
    obj->Filt.Filt1st = 0.0f;
    obj->Filt.LastRaw = -9999.0f;
    /* 平常即滤波状态 */
    obj->Filt.StableStd = 1U;
    obj->Filt.StablePrec = 1U;
    obj->Filt.CntStd = 0U;
    obj->Filt.CntPrec = 0U;
    obj->Filt.MedOut = 0.0f;
}






/*
IR红外数据接收
*/
int ir_receive(IR_Handler_t* ir_obj,char *buf, int bufsz, int timeout, int bytes_timeout)
{
    int len = 0;
    while(1)
    {
			  rt_sem_control(ir_obj->rx_sem, RT_IPC_CMD_RESET, RT_NULL);
        int rc = rt_device_read(ir_obj->serial_ir, 0, buf + len, bufsz);
        if(rc > 0)
        {
            timeout = bytes_timeout;
            len += rc;
            bufsz -= rc;
            if(bufsz == 0)
                break;
            continue;
        }
        if(rt_sem_take(ir_obj->rx_sem, rt_tick_from_millisecond(timeout)) != RT_EOK)
            break;
        timeout = bytes_timeout;
    }
    return len;
}

/**************************传感器响应数据提取**************************/
/*
plus版传感器发送命令后直接响应数据，没有echo命令
标准版传感器发送命令后会先响应命令，然后再响应具体对应的数据
*/
char* process_string(const char* str) 
{
    int colon_count = 0;
    const char* second_colon = NULL;
    
    // 统计冒号个数，并找到第二个冒号的位置
    for (const char* p = str; *p != '\0'; ++p) 
	  {
        if (*p == ':') 
				{
            colon_count++;
            if (colon_count == 2) 
						{
                second_colon = p;
                break;
            }
        }
    }
    
    // 如果有两个冒号，返回第二个冒号后的字符串
    if (colon_count == 2 && second_colon != NULL) 
		{
        return (char*)(second_colon + 1);
    }
    
    // 如果包含一个冒号或者没有冒号，则返回原字符串
    return (char*)str+1;
}

/* 调试：寄存器访问失败时打印原因、请求、原始应答（PRB 诊断用）。 */
static void ir_reg_dbg_fail(const char *why, const char *req, const char *resp,
                            const IR_Handler_t *obj, const char *raw,
                            const char *calc_lrc)
{
    int i;
    const char *addr = (obj != RT_NULL) ? obj->device_add : RT_NULL;

    rt_kprintf("[ir_reg] FAIL %s", why);
    if (addr != RT_NULL)
    {
        rt_kprintf(" addr=%c%c", addr[0], addr[1]);
    }
    if (req != RT_NULL)
    {
        rt_kprintf(" tx=%s", req);
    }
    if (raw != RT_NULL)
    {
        rt_kprintf(" raw=%s", raw);
    }
    if ((calc_lrc != RT_NULL) && (calc_lrc[0] != '\0'))
    {
        rt_kprintf(" lrc=%c%c", calc_lrc[0], calc_lrc[1]);
    }
    rt_kprintf(" rx=");
    if (resp != RT_NULL)
    {
        for (i = 0; (i < 80) && (resp[i] != '\0'); i++)
        {
            unsigned char ch = (unsigned char)resp[i];
            if ((ch >= 0x20) && (ch < 0x7F))
            {
                rt_kprintf("%c", (char)ch);
            }
            else
            {
                rt_kprintf("\\x%02X", ch);
            }
        }
    }
    rt_kprintf("\n");
}

/* 通用 Modbus ASCII 单寄存器访问；与测量任务共用 UART8 互斥锁。 */
static int ir_reg_exchange(IR_Handler_t *ir_obj, uint8_t func, uint16_t reg,
                           uint16_t write_value, uint16_t *read_value)
{
    char cmd[18] = {0};
    char resp[96] = {0};
    char raw_hex[5] = {0};
    char calc_lrc[3] = {0};
    char *raw;
    int len;
    int raw_len;
    int result;
    uint16_t got_reg;
    uint16_t got_value;

    if ((ir_obj == RT_NULL) || (ir_obj->serial_ir == RT_NULL) ||
        (g_ir_bus_lock == RT_NULL) ||
        ((func != IR_REG_READ_CMD) && (func != IR_REG_WIRTE_CMD)))
    {
        return -RT_EINVAL;
    }
    if (rt_mutex_take(g_ir_bus_lock, RT_WAITING_FOREVER) != RT_EOK)
    {
        return -RT_ETIMEOUT;
    }

    result = -RT_ERROR;
    while (rt_device_read(ir_obj->serial_ir, 0, resp, sizeof(resp)) > 0);
    memset(resp, 0, sizeof(resp));
    rt_sem_control(ir_obj->rx_sem, RT_IPC_CMD_RESET, RT_NULL);

    if (func == IR_REG_READ_CMD)
    {
        (void)snprintf(cmd, sizeof(cmd), ":%c%c03%04X0001",
                       ir_obj->device_add[0], ir_obj->device_add[1],
                       (unsigned int)reg);
    }
    else
    {
        (void)snprintf(cmd, sizeof(cmd), ":%c%c06%04X%04X",
                       ir_obj->device_add[0], ir_obj->device_add[1],
                       (unsigned int)reg, (unsigned int)write_value);
    }
    ir_obj->get_lrc(&cmd[1], 12U, &cmd[13]);
    cmd[15] = '\r';
    cmd[16] = '\n';

    if (ir_obj->ir_send(cmd, 17) != 17)
    {
        ir_reg_dbg_fail("send", cmd, resp, ir_obj, RT_NULL, RT_NULL);
        goto ir_reg_done;
    }
    len = ir_receive(ir_obj, resp, (int)sizeof(resp) - 1, 80, 80);
    if (len < 10)
    {
        ir_reg_dbg_fail("timeout", cmd, resp, ir_obj, RT_NULL, RT_NULL);
        result = -RT_ETIMEOUT;
        goto ir_reg_done;
    }
    resp[(len < ((int)sizeof(resp) - 1)) ? len : ((int)sizeof(resp) - 1)] = '\0';
    raw = process_string(resp);
    raw_len = (int)strlen(raw);
    if ((raw_len < 14) ||
        !ir_obj->is_add_right(raw, ir_obj->device_add))
    {
        ir_reg_dbg_fail("addr", cmd, resp, ir_obj, raw, RT_NULL);
        goto ir_reg_done;
    }
    ir_obj->get_lrc(raw, (uint8_t)(raw_len - 4), calc_lrc);
    if (!ir_obj->is_lrc_right(&raw[raw_len - 4], calc_lrc))
    {
        ir_reg_dbg_fail("lrc", cmd, resp, ir_obj, raw, calc_lrc);
        goto ir_reg_done;
    }

    if (func == IR_REG_READ_CMD)
    {
        if ((raw[2] != '0') || (raw[3] != '3') ||
            (raw[4] != '0') || (raw[5] != '2'))
        {
            ir_reg_dbg_fail("func_read", cmd, resp, ir_obj, raw, RT_NULL);
            goto ir_reg_done;
        }
        memcpy(raw_hex, &raw[6], 4U);
        *read_value = (uint16_t)strtoul(raw_hex, RT_NULL, 16);
    }
    else
    {
        if ((raw_len < 16) || (raw[2] != '0') || (raw[3] != '6'))
        {
            ir_reg_dbg_fail("func_write", cmd, resp, ir_obj, raw, RT_NULL);
            goto ir_reg_done;
        }
        memcpy(raw_hex, &raw[4], 4U);
        got_reg = (uint16_t)strtoul(raw_hex, RT_NULL, 16);
        memset(raw_hex, 0, sizeof(raw_hex));
        memcpy(raw_hex, &raw[8], 4U);
        got_value = (uint16_t)strtoul(raw_hex, RT_NULL, 16);
        if ((got_reg != reg) || (got_value != write_value))
        {
            ir_reg_dbg_fail("echo", cmd, resp, ir_obj, raw, RT_NULL);
            goto ir_reg_done;
        }
    }
    result = RT_EOK;

ir_reg_done:
    rt_mutex_release(g_ir_bus_lock);
    return result;
}

int ir_reg_read_u16(IR_Handler_t *ir_obj, uint16_t reg, uint16_t *value)
{
    if (value == RT_NULL)
    {
        return -RT_EINVAL;
    }
    return ir_reg_exchange(ir_obj, IR_REG_READ_CMD, reg, 0U, value);
}

int ir_reg_write_u16(IR_Handler_t *ir_obj, uint16_t reg, uint16_t value)
{
    return ir_reg_exchange(ir_obj, IR_REG_WIRTE_CMD, reg, value, RT_NULL);
}
/*
获取/设置IR传感器数据
@para  cmd       命令类型
@para  ir_obj    红外传感器设备对象句柄
@para  user_data 用户数据
*/
void get_set_ir_data(ir_cmd_t cmd,IR_Handler_t* ir_obj,char* user_data)
{
	   uint8_t len = 0,i=0,cnt = 0,j=0,k=0;
	   rt_bool_t bus_locked = RT_FALSE;
	   if (g_ir_bus_lock != RT_NULL)
	   {
		   if (rt_mutex_take(g_ir_bus_lock, RT_WAITING_FOREVER) != RT_EOK) return;
		   bus_locked = RT_TRUE;
	   }
	   memset(ir_obj->response_data,0,RESPONSE_DATA_BUFFER_SIZE);
		 memset(ir_obj->response_raw_data,0,RESPONSE_DATA_BUFFER_SIZE);
	   char *str;

     /* DMA接收模式下，清空缓冲区残留数据，防止上一次未读完的响应混入本次命令结果 */
     {
         char drain[64];
         while (rt_device_read(ir_obj->serial_ir, 0, drain, sizeof(drain)) > 0);
     }

		 switch((uint8_t)cmd)
		 {
			 case GET_GAS_CON:     //获取气体浓度
												get_gas_concentration(ir_obj); 
			                  //rt_thread_mdelay(1); 
												break;
			 case GET_SENSOR_STA:  //获取传感器状态
												get_sensor_status(ir_obj); 
			                  //rt_thread_mdelay(1); 
												break;
			 case GET_MODULE_TEMP: //获取传感器温度
												get_module_temp(ir_obj); 
			                  //rt_thread_mdelay(1); 
												break;
			 case GET_FRACTION_UNIT: //获取单位系数
				                get_sensor_fraction_unit(ir_obj); 
			                  //rt_thread_mdelay(1); 
												break;
			 case GET_SENSOR_ID:  //获取sensor唯一ID
				                get_sensor_id(ir_obj); 
			                 // rt_thread_mdelay(1); 
												break;
			 case GET_SENSOR_VER:	//获取传感器固件版本
				                get_sensor_sofeware_version(ir_obj); 
			                  //rt_thread_mdelay(1);  
												break;
			 case GET_SENSOR_TYPE: //获取传感器类型 	
				                get_sensor_type(ir_obj); 
			                  //rt_thread_mdelay(1); 
												break;
			 case SPAN_GAS_READING: //满量程读取 	------0x0054
				                span_gas_reading(ir_obj); 
			                  //rt_thread_mdelay(1);  
												break;
			 case ZERO_GAS_READING:	//零点气体读取  ----0x000A
				                get_gas_concentration(ir_obj); 
			                  //rt_thread_mdelay(1); 
												break;
			 case ZERO_GAS_STRENGTH_READING://零点强度读取 ----0x0047
				                zero_gas_strength_reading(ir_obj); 
			                  //rt_thread_mdelay(1); 
												break;
			 case ZERO_CAL_CONFIRM: //零点校准确认 
				                zero_point_calibrating_confirm(ir_obj,user_data);
			                  //rt_thread_mdelay(1); 
												break;
			 case SPAN_CAL_CONFIRM: //满量程校准确认
				                span_gas_calibrating_confirm(ir_obj,user_data);
			                  //rt_thread_mdelay(1); 
												break;
			 case FAC_ZERO_READ:   //读取出厂零点值
				                fac_zero_point_read(ir_obj,user_data);
			                  //rt_thread_mdelay(1); 
												break;
			 case FAC_SPAN_READ:   //读取出厂满量程值  ----0x005A 工厂量程校准值 通过读取该值并写入寄存器0x0054 ，可将smartGAS FLOW EVO 量程 点重置为出厂默认值
				                fac_span_point_read(ir_obj,user_data);
			                  //rt_thread_mdelay(1); 
												break;
			 case ZERO_POINT_RESET://零点恢复出厂
												Zero_point_reset(ir_obj,user_data);
			                  //rt_thread_mdelay(1); 
			                  break;
			 case SPAN_POINT_RESET://满量程恢复出厂
				                Span_point_reset(ir_obj,user_data);
			                  //rt_thread_mdelay(1); 
												break;
			 case RESET_TO_FACTORY: //50PPM PLUS传感器恢复出厂
				                factory_reset_50_plus(ir_obj,RT_NULL);
			                  //rt_thread_mdelay(1); 
												break;
			 case PREHEAT_STAT:
				                get_preheat_status(ir_obj,RT_NULL); 
				               //rt_thread_mdelay(1); 
												break;
       default:break;
		 }

		/*根据不同命令接收到数据做数据解析*/		 
	  len = ir_receive(ir_obj,ir_obj->response_data,RESPONSE_DATA_BUFFER_SIZE,50,80);  //DMA模式下timeout需足够长以等待空闲线中断
    
		/*传感器在线状态检测*/
	  if(len<10)  //如果传感器不在线，收到的数据只是发送的命令---长度为17字节
		{
					ir_obj->offline_cnt++; 
			    if(ir_obj->offline_cnt>20)
					{
						  //rt_kprintf("sensor off line\n");
						  ir_obj->is_IR_exist = 0;  //传感器不在线时，将状态标记为0同时复位相关信息
						  if(rt_strlen(ir_obj->obtained_val.unique_device_num)>1)
							{
									strcpy(ir_obj->obtained_val.T_Modual_val,"N/A");
									memset(ir_obj->obtained_val.device_type,0,sizeof(ir_obj->obtained_val.device_type));
									memset(ir_obj->obtained_val.fraction_unit_ch,0,sizeof(ir_obj->obtained_val.fraction_unit_ch));
									memset(ir_obj->obtained_val.software_version,0,sizeof(ir_obj->obtained_val.software_version));
									memset(ir_obj->obtained_val.unique_device_num,0,sizeof(ir_obj->obtained_val.unique_device_num));
							}
					}
					goto ir_data_done;
		}
		if(len>=0)
		{
			 if(ir_sf6_debug) 
			 {
				 rt_kprintf("Full response data->: %s",ir_obj->response_data); 
			 }
			 str = process_string(ir_obj->response_data);
			 if(ir_sf6_debug)
			 {
					rt_kprintf("data to be addressed->: %s",str); 
			 }
			 strncpy(ir_obj->response_raw_data,str,strlen(str));
			 if(ir_sf6_debug)            //debug输出到串口
       {
				 rt_kprintf("response_data raw data: %s\n",ir_obj->response_raw_data);
			 }
			 //将返回的数据做一次LRC计算，用于后面与读到的数据中的LRC值比较
			 //-4用于计算不带LRC和\r\n后实际数据长度
			 ir_obj->get_lrc( ir_obj->response_raw_data,rt_strlen(ir_obj->response_raw_data)-4,ir_obj->cal_lrc);
			 if(ir_sf6_debug)
			 {
					 rt_kprintf("device_add:%c%c\n",ir_obj->device_add[0],ir_obj->device_add[1]);
					 rt_kprintf("response_add:%c%c\n",ir_obj->response_raw_data[0],ir_obj->response_raw_data[1]);
					 rt_kprintf("response_LRC:%c%c\n",*((ir_obj->response_raw_data + (rt_strlen(ir_obj->response_raw_data)-4))),*((ir_obj->response_raw_data + (rt_strlen(ir_obj->response_raw_data)-4))+1));
					 rt_kprintf("CAL_LRC:%c%c\n",ir_obj->cal_lrc[0],ir_obj->cal_lrc[1]);
			 }

			 /*判断返回的地址是否是目标传感器地址相等,不相等将该包丢弃*/
			 if(ir_obj->is_add_right(ir_obj->response_raw_data, ir_obj->device_add))
			 {
				  if(ir_sf6_debug)
			    { 
				      rt_kprintf("add correct\n");
					}
					/*计算比较LRC与收到的LRC是否相等，不相等将包丢弃*/
				  //(ir_obj->response_raw_data + (rt_strlen((char*)ir_obj->response_raw_data)-4)) 偏移到接收到的数据中LRC起始位置
					if(ir_obj->is_lrc_right((ir_obj->response_raw_data + (rt_strlen(ir_obj->response_raw_data)-4)),ir_obj->cal_lrc))
					{
						  if(ir_sf6_debug)
			        { 
						      rt_kprintf("lrc correct\n");
							}
							ir_obj->echo_flag = RT_TRUE;
							
						  /*查看接收到的是回音还是响应数据--0：为echo，大于0表示具体响应数据*/
              ir_obj->num_of_response_byte = (ir_obj->response_raw_data[NUM_OF_BYTE_OFFSET] - '0') * 10 + (ir_obj->response_raw_data[NUM_OF_BYTE_OFFSET + 1]) - '0';
						  //rt_kprintf("num_of_response_byte:%d\n",ir_obj->num_of_response_byte);
						  if ((ir_obj->response_raw_data[2] == '0') &&
						      (ir_obj->response_raw_data[3] == '3') &&
						      (ir_obj->num_of_response_byte == 0))
							{
									if(ir_sf6_debug)
									{
									  rt_kprintf("echo from sensor: %s\n", ir_obj->response_raw_data);
									}
									/* A read-command echo contains the register address, not data. */
							}
							else if (((ir_obj->cmd_type == CONCENTRATION_R) ||
							          (ir_obj->cmd_type == T_MODULE_R) ||
							          (ir_obj->cmd_type == STATUSFLAG_R)) &&
							         ((ir_obj->response_raw_data[2] != '0') ||
							          (ir_obj->response_raw_data[3] != '3') ||
							          (ir_obj->num_of_response_byte != 2) ||
							          (rt_strlen(ir_obj->response_raw_data) != 14)))
							{
									/* Keep the last valid value when a short or mismatched frame arrives. */
									if(ir_sf6_debug)
									{
										rt_kprintf("invalid realtime frame ignored: %s\n",
										           ir_obj->response_raw_data);
									}
							}
							/*不等于0表示有具体数据返回，进入处理--根据命令状态查表执行相应的处理函数*/
							else
							{
									if(ir_sf6_debug)
								  {
									   rt_kprintf("Corrisponding responese: %s\n", ir_obj->response_raw_data);
									}
									ir_obj->is_IR_exist = 1;
						      ir_obj->offline_cnt = 0;
									rt_enter_critical();
									response_data_process(ir_obj->cmd_type,ir_obj);
									rt_exit_critical();
							}
					}
					else
					{
						  if(ir_sf6_debug)
							{
									rt_kprintf("LRC ERROR!\n");
							}
					}
		 	 }
			 else
			 {
				   if(ir_sf6_debug)
				   {
						  rt_kprintf("wrong addr\n");
					 }
			 }
			 memset(ir_obj->response_data,0,RESPONSE_DATA_BUFFER_SIZE);
			 memset(ir_obj->response_raw_data,0,RESPONSE_DATA_BUFFER_SIZE);
		}
ir_data_done:
		if (bus_locked != RT_FALSE) rt_mutex_release(g_ir_bus_lock);
}


/*
主页面数据读取 
*/
/*
主页面数据读取 
*/
/*
主页面数据读取 
*/
void main_page(range_type_t range_t, char *user_data)
{
    static range_type_t current_range = _50_PPM;
    static uint8_t lockin_applied = 0U;
    IR_Handler_t *ir_obj;
    float conc;
    rt_bool_t oor;
    uint8_t do_up;
    uint8_t do_down;

    (void)range_t;
    (void)user_data;

    if (current_range == _50_PPM)
    {
        ir_obj = &IR1_handler;
    }
    else
    {
        ir_obj = &IR2_handler;
    }

    /* Restore the saved 50ppm lock-in period once the sensor is online. */
    if ((lockin_applied == 0U) && (IR1_handler.is_IR_exist != RT_FALSE))
    {
        if (ir_reg_write_u16(&IR1_handler, REG_ADD_LOCKIN,
                             (uint16_t)g_filter_lockin) == RT_EOK)
        {
            lockin_applied = 1U;
        }
    }

    get_set_ir_data(GET_GAS_CON, ir_obj, RT_NULL);
    rt_thread_mdelay(20);
    get_set_ir_data(GET_SENSOR_STA, ir_obj, RT_NULL);
    rt_thread_mdelay(10);
    /* 测量循环同步刷新 50ppm 红外温度，否则 module_Temp 停在标定/信息页的旧值 */
    get_set_ir_data(GET_MODULE_TEMP, &IR1_handler, RT_NULL);
    rt_thread_mdelay(10);

    conc = ir_obj->obtained_val.gas_concentration_float;
    oor = ir_obj->obtained_val.is_out_of_range;
    do_up = 0U;
    do_down = 0U;

    if (ir_obj == &IR1_handler)
    {
        set_sta_50ppm(oor);
    }
    else
    {
        set_sta_1000ppm(oor);
    }

    /* 50->1000: OOR or conc>55; 1000->50: conc<45 and not OOR */
    switch (current_range)
    {
        case _50_PPM:
            if ((oor != RT_FALSE) || (conc > 55.0f))
            {
                do_up = 1U;
            }
            break;
        case _1000_PPM:
            if ((conc < 45.0f) && (oor == RT_FALSE))
            {
                do_down = 1U;
            }
            break;
        default:
            break;
    }

    if (do_up != 0U)
    {
        current_range = _1000_PPM;
        set_range_type(_1000_PPM);
        set_sta_50ppm(RT_TRUE);
        rt_kprintf(">>> SWITCH to 1000ppm (conc=%.2f oor=%d)\n", conc, (int)oor);
    }
    else if (do_down != 0U)
    {
        current_range = _50_PPM;
        set_range_type(_50_PPM);
        set_sta_50ppm(RT_FALSE);
        rt_kprintf(">>> SWITCH to 50ppm (conc=%.2f oor=%d)\n", conc, (int)oor);
    }
}
/*
获取传感器状态
*/
void get_sensor_sta(range_type_t range_t,char*user_data)
{
	    switch(((uint8_t) range_t))
			{
				case _50_PPM:
					    //read sensor status 
							get_set_ir_data(GET_SENSOR_STA,&IR1_handler,RT_NULL);
							//set sensor status
							set_sta_50ppm(IR1_handler.obtained_val.is_out_of_range);
							break;
#ifdef IR2_ENABLE
				case _1000_PPM:
					    get_set_ir_data(GET_SENSOR_STA,&IR2_handler,RT_NULL);
							//set sensor status
							set_sta_1000ppm(IR2_handler.obtained_val.is_out_of_range);
							break;
#endif
				default:break;
			}
}

/*
校准页面数据读取
*/
void cal_page(range_type_t range_t,char*user_data)
{
	   if(!get_standby_status())
		 {
				 if(range_t==_50_PPM)
				 {
						//读取气体浓度
						get_set_ir_data(GET_GAS_CON,&IR1_handler,RT_NULL);         //0x000A
						rt_thread_mdelay(10); 
					  //零点强度读取 ----0x0047
						get_set_ir_data(ZERO_GAS_STRENGTH_READING,&IR1_handler,RT_NULL);  
						rt_thread_mdelay(10); 
						/*读取--量程”寄存器（0x0054---Span_Old）*/ 
						get_set_ir_data(SPAN_GAS_READING,&IR1_handler,RT_NULL);
						rt_thread_mdelay(10);
					  #if 0
						/*读取出厂零点值*/  /*出厂零点校准值---通过读取该值并将其写入IR_4tagnew ，可将smartGAS FLOWEVO零点重置为出厂默认(软件版本5.30及更高版本)*/
						get_set_ir_data(FAC_ZERO_READ,&IR1_handler,RT_NULL);
					  /*读取出厂满量程值 *//*工厂量程校准值 --通过读取该值并写入寄存器0x0054，可将smartGAS FLOWEVO 量程点重置为出厂默认值*/
						get_set_ir_data(FAC_SPAN_READ,&IR1_handler,RT_NULL);
						rt_thread_mdelay(10);
					  #endif 
						get_set_ir_data(GET_MODULE_TEMP,&IR1_handler,RT_NULL);
						rt_thread_mdelay(10);
				 }
#ifdef IR2_ENABLE
				 else if(range_t==_1000_PPM)
				 {
						//读取气体浓度
						get_set_ir_data(GET_GAS_CON,&IR2_handler,RT_NULL);         //0x000A
						rt_thread_mdelay(10);
						//读取零点强度
						get_set_ir_data(ZERO_GAS_STRENGTH_READING,&IR2_handler,RT_NULL);
						rt_thread_mdelay(10);
						/*读取--量程”寄存器（0x0054---Span_Old）*/
						get_set_ir_data(SPAN_GAS_READING,&IR2_handler,RT_NULL);
						rt_thread_mdelay(10);
					  #if 0
						/*读取出厂零点值*/
						get_set_ir_data(FAC_ZERO_READ,&IR2_handler,RT_NULL);
						rt_thread_mdelay(10);
						/*读取出厂满量程值*/
						get_set_ir_data(FAC_SPAN_READ,&IR2_handler,RT_NULL);
						rt_thread_mdelay(10);
					  #endif
						get_set_ir_data(GET_MODULE_TEMP,&IR2_handler,RT_NULL);
						rt_thread_mdelay(10);
				 }
#endif
		 }
         
}



/*零点校准确认*/
void zero_cal_conf(range_type_t range_t,char*user_data)
{
	   uint8_t cnt = 0; 
		 if(range_t==_50_PPM)
		 {
			    get_set_ir_data(ZERO_CAL_CONFIRM,&IR1_handler,user_data);
			    while(IR1_handler.obtained_val.zero_cal_sta !=RT_TRUE)
          {
						 cnt++;
					   rt_thread_mdelay(50);
						 if(cnt>5)
						 {
									cnt = 0;break;
						 }
					}
		 }
#ifdef IR2_ENABLE
		 else if(range_t==_1000_PPM)
		 {
			    get_set_ir_data(ZERO_CAL_CONFIRM,&IR2_handler,user_data);
			    while(IR2_handler.obtained_val.zero_cal_sta !=RT_TRUE)
					{
						  cnt++;
						  rt_thread_mdelay(50);
						  if(cnt>5)
							{
									cnt = 0;break;
							}
					}
		 }
#endif
		 rt_thread_mdelay(500);
		 /* 主界面预热自动零点完成后回到 MAIN_PAGE，避免卡在 CAL_PAGE */
		 if (g_zero_return_main != 0U)
		 {
				 g_zero_return_main = 0U;
				 set_ir_ops(MAIN_PAGE);
		 }
		 else
		 {
				 set_ir_ops(CAL_PAGE);
		 }
}



/*
零点复位
*/
void zero_point_reset_to_fac(range_type_t range_t,char*user_data)
{
	   uint8_t cnt = 0;
		 if(range_t==_50_PPM)
		 {
			   get_set_ir_data(ZERO_POINT_RESET,&IR1_handler,user_data);
			    while(IR1_handler.obtained_val.zero_cal_sta!=RT_TRUE)
					{
						  cnt++;
						  rt_thread_mdelay(50); 
						  if(cnt>10)
							{
									break;
							}
					}
		 }
#ifdef IR2_ENABLE
		 else if(range_t==_1000_PPM)
		 {
			    get_set_ir_data(ZERO_POINT_RESET,&IR2_handler,user_data);
					while(IR2_handler.obtained_val.zero_cal_sta!=RT_TRUE)
					{
						  cnt++;
						  rt_thread_mdelay(50);
						  if(cnt>10)
							{
									break;
							}
					}
		 }
#endif
		 
		 set_ir_ops(CAL_PAGE);
}


/*
满量程复位
*/
void span_point_reset_to_fac(range_type_t range_t,char*user_data)
{
	   uint8_t cnt = 0; 
		 if(range_t==_50_PPM)
		 {
			   get_set_ir_data(SPAN_POINT_RESET,&IR1_handler,user_data);
			    while(IR1_handler.obtained_val.span_cal_sta!=RT_TRUE)
					{
							cnt++;
						  rt_thread_mdelay(50);
						  if(cnt>10)
							{
									break;
							}
					}
		 }
#ifdef IR2_ENABLE
		 else if(range_t==_1000_PPM)
		 {
			    get_set_ir_data(SPAN_POINT_RESET,&IR2_handler,user_data);
					while(IR2_handler.obtained_val.span_cal_sta!=RT_TRUE)
					{
							cnt++;
						  rt_thread_mdelay(50);
						  if(cnt>10)
							{
									break;
							}
					}
		 }
#endif
		
		 set_ir_ops(CAL_PAGE);
}


/*
满量程校准确认
*/
void span_cal_conf(range_type_t range_t,char*user_data)
{
	   uint8_t cnt = 0;
		 if(range_t==_50_PPM)
		 {
			  get_set_ir_data(SPAN_CAL_CONFIRM,&IR1_handler,user_data);
			  while(IR1_handler.obtained_val.span_cal_sta!=RT_TRUE)
				{
						cnt++;
					  rt_thread_mdelay(50);
					  if(cnt>10)
						{
									break;
						}
				}
		 }
#ifdef IR2_ENABLE
		 else if(range_t==_1000_PPM)
		 {
			 get_set_ir_data(SPAN_CAL_CONFIRM,&IR2_handler,user_data);
			  while(IR2_handler.obtained_val.span_cal_sta!=RT_TRUE)
				{
						cnt++;
					  rt_thread_mdelay(50);
					  if(cnt>10)
						{
									break;
						}
				}
		 }
#endif
		 set_ir_ops(CAL_PAGE);	
}



void idle_process(range_type_t range_t,char*user_data)
{
		  rt_kprintf("idle status.....\n");
	    rt_thread_mdelay(100);
}


/*获取传感器信息*/
void get_info(range_type_t range_t,char*user_data)
{
				get_set_ir_data(GET_SENSOR_TYPE,&IR1_handler,RT_NULL);
				rt_thread_mdelay(110);

			  get_set_ir_data(GET_SENSOR_ID,&IR1_handler,RT_NULL);
				rt_thread_mdelay(110);

				get_set_ir_data(GET_SENSOR_VER,&IR1_handler,RT_NULL);
				rt_thread_mdelay(110);

				get_set_ir_data(GET_FRACTION_UNIT,&IR1_handler,RT_NULL);
				rt_thread_mdelay(110);
        
#ifdef IR2_ENABLE
	      get_set_ir_data(GET_FRACTION_UNIT,&IR2_handler,RT_NULL);
				rt_thread_mdelay(110);
			  get_set_ir_data(GET_SENSOR_TYPE,&IR2_handler,RT_NULL);
				rt_thread_mdelay(110);

			  get_set_ir_data(GET_SENSOR_ID,&IR2_handler,RT_NULL);
				rt_thread_mdelay(110);

			  get_set_ir_data(GET_SENSOR_VER,&IR2_handler,RT_NULL);
			  rt_thread_mdelay(110);
#endif

			  
}


//50ppm PLUS传感器恢复出厂
void reset_to_factory_50(range_type_t range_t,char*user_data)
{
	    uint16_t len = 0;
	    static rt_bool_t flag = RT_TRUE;
	    memset(IR1_handler.response_data,0,RESPONSE_DATA_BUFFER_SIZE);
			memset(IR1_handler.response_raw_data,0,RESPONSE_DATA_BUFFER_SIZE);
	    if(flag)    //只执行一次
			{
					flag = RT_FALSE;
				  factory_reset_50_plus(&IR1_handler,RT_NULL);
			}
	    
	    while(get_ir_ops()==RESET_TO_FACTORY_50)
			{
				  memset(IR1_handler.response_data,0,RESPONSE_DATA_BUFFER_SIZE);
					/*根据不同命令接收到数据做数据解析*/		 
					len = ir_receive(&IR1_handler,IR1_handler.response_data,RESPONSE_DATA_BUFFER_SIZE,50000,1000);
				  rt_kprintf("%s",IR1_handler.response_data);
				  if(strstr(IR1_handler.response_data,"init done")!=RT_NULL)
					{
							IR1_handler.obtained_val.sensor_reset_to_fac_sta = RT_TRUE;
	            rt_kprintf("factory reset complete!\n");
						  set_ir_ops(CAL_PAGE);
						  flag = RT_TRUE;
						  break;
					}
					else
					{
						  IR1_handler.obtained_val.sensor_reset_to_fac_sta = RT_FALSE;
							break;
					}
					rt_thread_mdelay(20);
			}
			 
			
}


/************任务**********/
ir_operation_t cmd_table[] =
{
	{MAIN_PAGE               ,main_page},
  {CAL_PAGE                ,cal_page},
	{ZERO_CAL_CONF           ,zero_cal_conf},
	{SPAN_CAL_CONF           ,span_cal_conf},
	{GET_INFO                ,get_info},
	{ZERO_POINT_RESET_TO_FAC ,zero_point_reset_to_fac},
	{SPAN_POINT_RESET_TO_FAC ,span_point_reset_to_fac},
	{IDLE_STA                ,idle_process},
	{GET_SENSOR_STATUS       ,get_sensor_sta},
	{RESET_TO_FACTORY_50     ,reset_to_factory_50},
};

 

/*ir 任务*/ 
ALIGN(RT_ALIGN_SIZE)
static char thread_ir1_stack[2048];
static struct rt_thread thread_ir1;
static void serial_thread_entry(void *parameter)
{
    uint16_t len = 0;
    ir_ops_init();
    static uint8_t repeat_cnt = 2;
    rt_kprintf("wait for sensor respose.....\n");

    while (len == 0 && repeat_cnt > 0) {
        len = ir_receive(&IR1_handler, IR1_handler.response_data, RESPONSE_DATA_BUFFER_SIZE, 1000, 1000);
        rt_kprintf("%s", IR1_handler.response_data);
        repeat_cnt--;
    }
    rt_kprintf("sensor respose completed......\n");
    rt_thread_mdelay(10);
    
    cmd_table[GET_INFO].func(_50_PPM, get_user_data());
    rt_thread_mdelay(10);
    cmd_table[GET_INFO].func(_1000_PPM, get_user_data());
    rt_thread_mdelay(10);
    cmd_table[GET_INFO].func(_50_PPM, get_user_data());

    while (1) 
		{
        cmd_table[get_ir_ops()].func(get_range_type(), get_user_data());
        rt_thread_mdelay(5);
    }
}


int IR_task(void)
{
    rt_err_t ret = RT_EOK;
    rt_kprintf("IR_task init...\n");
    if (g_ir_bus_lock == RT_NULL)
    {
        g_ir_bus_lock = rt_mutex_create("irbus", RT_IPC_FLAG_FIFO);
        if (g_ir_bus_lock == RT_NULL)
        {
            rt_kprintf("IR bus mutex create failed!\n");
            return -RT_ENOMEM;
        }
    }
    // 3. 初始化传感器对象（都使用 uart8 共享串口）
    IR_Handler_init(&IR1_handler, ir_shared_send, ir1_uart_input, "uart8", "50ppm");
    IR_Handler_init(&IR2_handler, ir_shared_send, ir2_uart_input, "uart8", "1000ppm");
 
    // 5. 移动平均滤波初始化
    moving_average_init(&moving_average_reading_ppm_data1, NUM_OF_RAW_SENSOR_DATA);
    moving_average_init(&moving_average_reading_ppm_data2, NUM_OF_RAW_SENSOR_DATA);

    // 6. 创建传感器任务线程
    rt_thread_init(&thread_ir1,
                   "sf6-task",
                   serial_thread_entry,
                   RT_NULL,
                   &thread_ir1_stack[0],
                   sizeof(thread_ir1_stack),
                   1,
                   50);
    rt_thread_startup(&thread_ir1);

    return ret;
}


/***********msh命令--用于串口控制台打开和关闭传感器收到的数据***********/
void show_sf6_full_debug_info(void)
{
		 ir_sf6_debug = 1;
}
MSH_CMD_EXPORT(show_sf6_full_debug_info,enable sf6 command & response data to console);


void close_sf6_full_debug_info(void)
{
		 ir_sf6_debug = 0;
}
MSH_CMD_EXPORT(close_sf6_full_debug_info,disable sf6 command & response data to console);


void show_sf6_reponse_raw_data(void)
{
		ir_sf6_debug_raw = 1;
}
MSH_CMD_EXPORT(show_sf6_reponse_raw_data,enable sf6 response raw data to console);


void close_sf6_reponse_raw_data(void)
{
		ir_sf6_debug_raw = 0;
}
MSH_CMD_EXPORT(close_sf6_reponse_raw_data,disable sf6 response raw data to console);


void close_1000ppm_debug_info(void)
{
		show_ir2_info = 0;
}
MSH_CMD_EXPORT(close_1000ppm_debug_info,disable _1000ppm response data to console);


void show_1000ppm_debug_info(void)
{
		show_ir2_info = 1;
}
MSH_CMD_EXPORT(show_1000ppm_debug_info,enable _1000ppm response data to console);


void close_50ppm_debug_info(void)
{
		show_ir1_info = 0;
}
MSH_CMD_EXPORT(close_50ppm_debug_info,disable _50ppm response data to console);


void show_50ppm_debug_info(void)
{
		show_ir1_info = 1;
}
MSH_CMD_EXPORT(show_50ppm_debug_info,enable _50ppm response data to console);


void set_ir_task_to_idle(void)
{
		set_ir_ops(IDLE_STA);
}
MSH_CMD_EXPORT(set_ir_task_to_idle,set_ir_task_to_idle);


void restore_factory_setting_50ppm()
{
		set_ir_ops(RESET_TO_FACTORY_50);
}
MSH_CMD_EXPORT(restore_factory_setting_50ppm,reset _50ppm sensor to facotry setting);
