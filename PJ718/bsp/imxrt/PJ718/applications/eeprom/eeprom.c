#include "IR_app.h"
#include <rtdevice.h>
#include "eeprom.h"
#include "modbus.h"
#include "public.h"
#include <stdio.h>
#include "IR-SF6.h"
#include "parameter.h"
#include "i2c_devices.h"

#define SIMPLIFY_CHINESE    6
#define TRADITIONAL_CHINESE 7
#ifndef EEP_I2CBUS_NAME
#define EEP_I2CBUS_NAME          "i2c1"  /* 连接的I2C总线设备名称 */
#endif

char model[32];
char sn[32];
 
static struct rt_i2c_bus_device *eep_i2c_bus = RT_NULL;
 
//写EEPROM
//write_addr:开始写入的地址 对24c02为0~255
//data:写入的数据
//number：数据个数
rt_err_t eeprom_i2c_write(rt_uint8_t write_addr, rt_uint8_t *data, rt_uint32_t data_len)
{
    rt_uint8_t buf[data_len+1];
    buf[0] = write_addr;
	  rt_memcpy(&buf[1],data,data_len);
    rt_size_t result;
    if(eep_i2c_bus!=RT_NULL) 
		{
			  rt_thread_mdelay(5); //避免连续写操作失败
				result = rt_i2c_master_send(eep_i2c_bus, EEP_ADDR, RT_I2C_WR, buf, data_len+1);
				if (result == (data_len+1))
				{
						return RT_EOK;       
				}
				else
				{
						return RT_ERROR;       
				}
		}
		else
		{
				return RT_ERROR;   
		}
}




 
//读EEPROM
//read_addr:开始读出的地址 对24c02为0~255
//number：数据个数
rt_err_t eeprom_i2c_read(rt_uint8_t read_addr, rt_uint32_t len, rt_uint8_t *buf)
{   
	  if(eep_i2c_bus!=RT_NULL) 
		{
			  rt_thread_mdelay(5);//延时不能删
        //通知要读哪个设备的哪个内存地址的内容，（告知是需要读read_addr）
        rt_i2c_master_send(eep_i2c_bus, EEP_ADDR, RT_I2C_WR, &read_addr, 1); 
				//读取到的内容存入buf
			  rt_thread_mdelay(5);//延时不能删
				if(len == rt_i2c_master_recv(eep_i2c_bus, EEP_ADDR, RT_I2C_RD, buf, len))//地址读数据
				{
					  return RT_EOK;  
				}
				else
				{
						return RT_ERROR;
				}
		}
    else
		{
				return RT_ERROR;	
		}
}
 
int i2c_eeprom(void)
{
	   uint8_t i = 0;
	   uint8_t ch;
     rt_err_t err = RT_ERROR;
	   uint8_t data = 0;
	   uint8_t val[3];
     uint8_t add_50[3];
		 uint8_t add_1000[3];
	   uint8_t bat_val[2];
	   rt_kprintf("read configurations...\n");
     //寻找设备
     eep_i2c_bus = rt_i2c_bus_device_find(EEP_I2CBUS_NAME);
		 if(eep_i2c_bus!=RT_NULL) 
		 {
			    
					rt_kprintf("EEPROM set i2c bus to %s\r\n", EEP_I2CBUS_NAME);
			    err =  RT_EOK;
			    rt_enter_critical();
			    if(eeprom_i2c_read(BAT_ACR,2,bat_val)==RT_EOK)
					{
						  rt_kprintf("bat val read ok:%x%x\n",bat_val[0],bat_val[1]);
						  set_bat_val(bat_val); 
					}
					else
					{
							rt_kprintf("bat val read failed\n");
						  err = RT_ERROR;
					}

			    //读取50ppm红外地址
			    rt_memset(add_50,0,3);
			    if(eeprom_i2c_read(IR50PPM_ADDR,2,add_50)==RT_EOK)
					{
						  rt_kprintf("ir 50ppm modbus address read ok:%s\n",add_50);
						  set_modbus_addr(get_ir1_handler(),add_50); 
					}
					else
					{
						  uint8_t addr_50[2] = {'1', '7'};
							set_modbus_addr(get_ir1_handler(),add_50); 
							rt_kprintf("ir 50ppm modbus address read failed\n");
						  err = RT_ERROR;
					}
					//读取1000ppm红外地址
			    rt_memset(add_1000,0,3);
			    if(eeprom_i2c_read(IR1000PPM_ADDR,2,add_1000)==RT_EOK)
					{
						  rt_kprintf("ir 1000ppm modbus address read ok :%s\n",add_1000);
						  set_modbus_addr(get_ir2_handler(),add_1000); 
					}
					else
					{
						  uint8_t addr_1000[2] = {'1', 'E'};
							rt_kprintf("power board modbus address read failed\n");
						  set_modbus_addr(get_ir2_handler(),add_1000); 
						  err = RT_ERROR;
					}
					//读取LCD背光亮度数据 
			    data = 0;
			    if(eeprom_i2c_read(LCD_BRIGHTNESS_ADDR,1,&data)==RT_EOK)
					{
						  rt_kprintf("LCD brightness read ok:%d\n",data);
						  //if(data==0) data = 100;
						  set_lcd_brightness(100);
					}
					else
					{
							rt_kprintf("LCD brightness read failed\n");
						  err = RT_ERROR;
					}

					//读取语言设置数据
					data = 0;
			    if(eeprom_i2c_read(LANGUAGE_ADDR,1,&data)==RT_EOK)
					{
						  rt_kprintf("language read ok:%d\n",data);
						  set_Language(data);
					}
			    else
					{
							rt_kprintf("language read failed\n");
						  err = RT_ERROR;
					}
					
					//读取语言类型设置数据
					data = 0;
			    if(eeprom_i2c_read(SC_TC_TYPE,1,&data)==RT_EOK)
					{
						  rt_kprintf("SC_TC_TYPE read ok:%d\n",data);
						  if(data >=255)
							{
							   data = TRADITIONAL_CHINESE;
							}
						  set_Language_type(data);
					}
			    else
					{
							rt_kprintf("SC_TC_TYPE read failed\n");
						  err = RT_ERROR;
					}
					
					//读取LCD背光待机时间
					data = 0;
			    if(eeprom_i2c_read(LCD_STANDBY_TIME,1,&data)==RT_EOK)
					{
						  rt_kprintf("lcd standby time read ok:%d\n",data);
						  if(data<250)
								set_standby_time(data);
							else
							  set_standby_time(1);
					}
			    else
					{
							rt_kprintf("lcd standby time read failed\n");
						  err = RT_ERROR;
					}
					
					//读取LCD背光待机使能状态
					data = 0;
			    if(eeprom_i2c_read(LCD_STANDBY_STA,1,&data)==RT_EOK)
					{
						  rt_kprintf("lcd standby sta read ok:%d\n",data);
						  if(data<=2)
								set_standby_sta(data);
							else
								set_standby_sta(1);
					}
			    else
					{
							rt_kprintf("lcd standby sta read failed\n");
						  err = RT_ERROR;
					}
					
					
					//读取自动关机时间
					data = 0;
			    if(eeprom_i2c_read(DEV_POWER_OFF_TIME,1,&data)==RT_EOK)
					{
						  rt_kprintf("auto power off time read ok:%d\n",data);
						  if(data<250)
								set_power_off_time(data);
							else
							  set_power_off_time(1);
					}
			    else
					{
							rt_kprintf("auto power off time read failed\n");
						  err = RT_ERROR;
					}

					//读取自动关机使能状态
					data = 0;
			    if(eeprom_i2c_read(DEV_POWER_OFF_STA,1,&data)==RT_EOK)
					{
						  rt_kprintf("auto power off sta read ok:%d\n",data);
						  if(data<=2)
								set_power_off_sta(data);
							else
								set_power_off_sta(1);
					}
			    else
					{
							rt_kprintf("auto power off sta read failed\n");
						  err = RT_ERROR;
					}


					//读取warning状态
					data = 0;
					if(eeprom_i2c_read(WARNING_STA,1,&data)==RT_EOK)
					{
						  rt_kprintf("warning sta read ok:%d\n",data);
						  if(data<=1)
								set_warning_sta(data); 
							else
								set_warning_sta(1);
					}
			    else
					{
							rt_kprintf("warning sta read failed\n");
						  err = RT_ERROR;
					}
					
					//读取报警阈值
					if(eeprom_i2c_read(WARNING_VAL,2,val)==RT_EOK)
					{
						  uint16_t dat = 0;
						  dat = (val[0]<<8)|val[1];
						  rt_kprintf("waring value read ok:%d,%d:%d\n",val[0],val[1],dat);
						  if(dat<=500)
								set_warning_val(dat); 
							else
								set_warning_val(dat);
					}
			    else
					{
							rt_kprintf("waring value read failed\n");
						  err = RT_ERROR;
					}
					
					//50ppm标气浓度
					rt_memset(val,0,2);
					if(eeprom_i2c_read(CAL_GAS_50,2,val)==RT_EOK)
					{
						  uint16_t dat = 0;
						  dat = (val[0]<<8)|val[1];
						  rt_kprintf("50 ppm cal gas value read ok:%d,%d:%d\n",val[0],val[1],dat);
						  if(dat<=1000)
								set_cal_gas_50ppm(dat); 
							else
								set_cal_gas_50ppm(50);
					}
			    else
					{
							rt_kprintf("50 ppm cal gas read failed\n");
						  err = RT_ERROR;
					}
					
					//1000ppm标气浓度
					rt_memset(val,0,2);
					if(eeprom_i2c_read(CAL_GAS_1000,2,val)==RT_EOK)
					{
						  uint16_t dat = 0;
						  dat = (val[0]<<8)|val[1];
						  rt_kprintf("1000 ppm cal gas value read ok:%d,%d:%d\n",val[0],val[1],dat);
						  if(dat<=1000)
								set_cal_gas_1000ppm(dat); 
							else
								set_cal_gas_1000ppm(50);
					}
			    else
					{
							rt_kprintf("1000 ppm cal gas read failed\n");
						  err = RT_ERROR;
					}
					//读取振动状态
					data = 0;
					if(eeprom_i2c_read(VIBRATION_STA,1,&data)==RT_EOK)
					{
						  rt_kprintf("vibration sta read ok:%d\n",data);
						  if(data<=1)
								set_vibration_sta(data); 
							else
								set_vibration_sta(1);
					}
			    else
					{
							rt_kprintf("vibration sta read failed\n");
						  err = RT_ERROR;
					}
					//读取beep状态
					data = 0;
					if(eeprom_i2c_read(BEEP_STA,1,&data)==RT_EOK)
					{
						  rt_kprintf("beep sta read ok:%d\n",data);
						  if(data<=1)
								set_beep_sta(data); 
							else
								set_beep_sta(1);
					}
			    else
					{
							rt_kprintf("beep sta read failed\n");
						  err = RT_ERROR;
					}
					
					//读取light状态 
					data = 0;
					if(eeprom_i2c_read(LIGHT_STA,1,&data)==RT_EOK)
					{
						  rt_kprintf("light sta read ok:%d\n",data);
						  if(data<=1)
								set_light_sta(data); 
							else
								set_light_sta(1);
					}
			    else
					{
							rt_kprintf("light sta read failed\n");
						  err = RT_ERROR;
					}

					//读取主题
					data = 0;
					if(eeprom_i2c_read(THEME_ADDR,1,&data)==RT_EOK)
					{
						  rt_kprintf("theme read ok:%d\n",data);
						  if(data<=1)
								set_theme(data); 
							else
								set_theme(1);
					}
			    else
					{
							rt_kprintf("theme read failed\n");
						  err = RT_ERROR;
					}
					
					//低电量阈值
					data = 0;
					if(eeprom_i2c_read(LOW_BAT_THRESHOLD,1,&data)==RT_EOK)
					{
						  rt_kprintf("low bat threshold read ok:%d\n",data);
						  if(data<=20)
								set_low_bat_threshold(data); 
							else
								set_low_bat_threshold(10);
					}
			    else
					{
							rt_kprintf("low bat threshold read failed\n");
						  err = RT_ERROR;
					}
					
					//峰值开关
					data = 0;
					if(eeprom_i2c_read(PEAK_SW,1,&data)==RT_EOK)
					{
						  rt_kprintf("peak sw status read ok:%d\n",data);
						  if(data<=1)
								set_peak_sta(data); 
							else
								set_peak_sta(0);
					}
			    else
					{
							rt_kprintf("low bat threshold read failed\n");
						  err = RT_ERROR;
					}
					
					/* 开机不恢复 EEPROM 旧设定温度，由主界面首次 TCACTTEMP+1 覆盖 */
					set_temp(30.0f);
					rt_kprintf("boot: skip EEPROM SET_TEMP, wait env+1 on main screen\n");

					tec_params_init_defaults();
					{
							uint8_t az = 0;
							uint8_t ir_corr = 0;
							union_float_t th;
							if (eeprom_i2c_read(AUTO_ZERO_WARMUP_ADDR, 1, &az) == RT_EOK)
							{
									if (az <= 1U)
									{
											set_auto_zero_after_warmup(az);
									}
							}
							if (eeprom_i2c_read(IR_TEMP_CORR_ADDR, 1, &ir_corr) == RT_EOK)
							{
									if (ir_corr <= 1U)
									{
											set_ir_temp_correction(ir_corr);
									}
							}
							if (eeprom_i2c_read(TEC_OVER_TH_ADDR, 4, th.data) == RT_EOK)
							{
									if ((th.val >= 0.1f) && (th.val <= 5.0f))
									{
											set_tec_over_th(th.val);
									}
							}
							if (eeprom_i2c_read(TEC_UNDER_TH_ADDR, 4, th.data) == RT_EOK)
							{
									if ((th.val >= 0.1f) && (th.val <= 5.0f))
									{
											set_tec_under_th(th.val);
									}
							}
							rt_kprintf("TEC th over=%.2f under=%.2f auto_zero=%u ir_corr=%u\n",
							           get_tec_over_th(), get_tec_under_th(),
							           (unsigned)get_auto_zero_after_warmup(),
							           (unsigned)get_ir_temp_correction());
					}
					
					//set coeffi
					union_float_t coeffi;
					if(eeprom_i2c_read(COEFFI,4,coeffi.data)==RT_EOK)
					{
							rt_kprintf("  coeffi read ok:%.2f\n",coeffi.val); 
							if(coeffi.val<150.0 && coeffi.val >=-20.0)
							{
									rt_kprintf("save coeffi ok:%.2f\n",coeffi.val); 
									set_temp_coeffi(coeffi.val);	 
							}							
							else
							{
									rt_kprintf("save coeffi ok: 0.0\n" );
									set_temp_coeffi( 0.0);	 
							}							
					}
					else
					{
							rt_kprintf("coeffi read failed\n");
							err = RT_ERROR;
					}
					/* IR correction coefficient is independent; old devices inherit TC K. */
					set_ir_temp_coeffi(get_temp_coeffi());
					if (eeprom_i2c_read(IR_TEMP_COEFFI_ADDR, 4, coeffi.data) == RT_EOK)
					{
							if ((coeffi.val < 150.0f) && (coeffi.val >= -20.0f))
							{
									set_ir_temp_coeffi(coeffi.val);
							}
					}
					//PUMP PWM
					data = 0;
					if(eeprom_i2c_read(PUMP_PWM_ADDR,1,&data)==RT_EOK)
					{
							rt_kprintf("PUMP_PWM_ADDR read ok:%d\n",data);
							if(data<100 && data >=1)
								set_pump_pwm(data); 
							else
								set_pump_pwm(20);
					}
					else
					{
							rt_kprintf("PUMP_PWM_ADDR read failed\n");
							err = RT_ERROR;
					}
					
					//MODE_ADDR：手动模式已关闭，固定自动(1)
					{
							uint8_t mode_auto = 1U;
							set_temp_control_mode(1U);
							(void)eeprom_i2c_write(MODE_ADDR, &mode_auto, 1);
							rt_kprintf("MODE_ADDR force Auto=1\n");
					}

					if(eeprom_i2c_read(MODEL_SN_FLAG,1,&data)==RT_EOK)
					{
						  rt_kprintf("MODEL_SN_FLAG ok:%x\n",data);
						  if(data == MODIFIED_FLAG)
							{
								  memset(model,0,sizeof( model));	
                  memset(sn,0,sizeof( sn));		
							     //读取model
									for(i=0;i<16;i++)
									{
											eeprom_i2c_read(MODEL_ADDR+i,1,&ch);
											if(ch == '#')
											{
													 model[i] = '\0';
													break;
											}
											 model[i] = ch;
									}
									rt_kprintf("MODEL read out:%s\n", model);

									//读取SN
									for(i=0;i<16;i++)
									{
											eeprom_i2c_read(SN_ADDR+i,1,&ch);
											if(ch == '#')
											{
													 sn[i] = '\0';
													break;
											}
											 sn[i] = ch;
									}
									rt_kprintf("SN read out:%s\n", sn);
							}
							else
							{
									 memset( model,0,sizeof( model));	
                   memset( sn,0,sizeof( sn));		
							}
					}
			    else
					{
							rt_kprintf("MODEL_SN_FLAG failed\n");
						  err = RT_ERROR;
					}
					
					rt_exit_critical();
		 }
     else
		 {
			    rt_kprintf("EEPROM device is not available\n");
					while(1) {;}
		 }
     return err;
}
 
 
