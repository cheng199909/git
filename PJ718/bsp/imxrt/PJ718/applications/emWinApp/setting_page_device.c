#include "public.h"
#include "DIALOG.h"
#include "string.h"
#include "NUMPAD.h"
#include "eeprom.h"
#include "parameter.h"
#include <stdlib.h>
#include <stdio.h>
#include "modbus.h"
#include "IR_app.h"
#include "lcd_emwin_app.h"
/*************************外部变量及函数引用**************************/
extern   uint8_t get_win_index(void);
extern   void create_login_page(GUI_HWIN win,void* para);

/*************************本地变量及函数引用**************************/
volatile uint8_t calibration_page;
volatile rt_bool_t change_add_sta = RT_FALSE;
static volatile setting_page_index cur_page_index; 

void set_page_index(setting_page_index val)
{
		cur_page_index = val;
}

setting_page_index get_page_index(void)
{
		return cur_page_index;
}

void set_change_add_sta(rt_bool_t val)
{
		change_add_sta = val;
}

rt_bool_t get_change_add_sta(void)
{
		return change_add_sta;
}


#define ID_WINDOW_6                (GUI_ID_USER + 0x33)
#define ID_TEXT_SENSOR50           (GUI_ID_USER + 0xA0)
#define ID_TEXT_SENSOR1000         (GUI_ID_USER + 0xA1)
#define ID_TEXT_MODBUS_SENSOR      (GUI_ID_USER + 0x4D)
#define ID_TEXT_STATUS_SENSOR      (GUI_ID_USER + 0x4E)
#define ID_EDIT_MODBUS_50PPM       (GUI_ID_USER + 0x41)
#define ID_EDIT_MODBUS_1000PPM     (GUI_ID_USER + 0x42)
#define ID_TEXT_SENSOR_TYPE50      (GUI_ID_USER + 0x96)
#define ID_TEXT_UNIQUE_ID50        (GUI_ID_USER + 0x97)
#define ID_TEXT_SOFTWARE_VER50     (GUI_ID_USER + 0x98)
#define ID_TEXT_FRA_UNIT50         (GUI_ID_USER + 0x99)
#define ID_TEXT_ONLINESTA50        (GUI_ID_USER + 0xA2)
#define ID_TEXT_ONLINESTA1000      (GUI_ID_USER + 0xA3)

#define ID_TEXT_SENSOR_TYPE50_TEXT      (GUI_ID_USER + 0xA4)
#define ID_TEXT_UNIQUE_ID50_TEXT        (GUI_ID_USER + 0xA5)
#define ID_TEXT_SOFTWARE_VER50_TEXT     (GUI_ID_USER + 0xA6)
#define ID_TEXT_FRA_UNIT50_TEXT         (GUI_ID_USER + 0xA7)
#define ID_BTN_50_CAL                   (GUI_ID_USER + 0x9E)
#define ID_BTN_1000_CAL                 (GUI_ID_USER + 0x9F)
#define ID_TEXT_MODBUS_BAT              (GUI_ID_USER + 0x40)
#define ID_EDIT_MODBUS_50PPM            (GUI_ID_USER + 0x41)
#define ID_EDIT_MODBUS_1000PPM          (GUI_ID_USER + 0x42)

#define ID_TEXT_SENSOR_TYPE1000         (GUI_ID_USER + 0x9A)
#define ID_TEXT_UNIQUE_ID1000           (GUI_ID_USER + 0x9B)
#define ID_TEXT_SOFTWARE_VER1000        (GUI_ID_USER + 0x9C)
#define ID_TEXT_FRA_UNIT1000            (GUI_ID_USER + 0x9D)

#define ID_TEXT_SENSOR_TYPE1000_TEXT    (GUI_ID_USER + 0xA8)
#define ID_TEXT_UNIQUE_ID1000_TEXT      (GUI_ID_USER + 0xA9)
#define ID_TEXT_SOFTWARE_VER1000_TEXT   (GUI_ID_USER + 0xAA)
#define ID_TEXT_FRA_UNIT1000_TEXT       (GUI_ID_USER + 0xAB)
/*设备设置界面创建资源*/
static const GUI_WIDGET_CREATE_INFO _aDialog_device_Create[] =
{
	{ WINDOW_CreateIndirect,   0,  ID_WINDOW_6,123,30,  345, 430},
	{ TEXT_CreateIndirect,     0,  ID_TEXT_SENSOR50,10, 3, 150, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_MODBUS_SENSOR,20, 35, 100, 60, 0, 0x0, 0 },
	{ EDIT_CreateIndirect,     0,  ID_EDIT_MODBUS_50PPM,125, 27, 40, 35, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_SENSOR_TYPE50,20, 70, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_UNIQUE_ID50,20, 102, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_SOFTWARE_VER50,20, 134, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_FRA_UNIT50,20, 166, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_ONLINESTA50,200, 35, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_SENSOR_TYPE50_TEXT,130, 70, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_UNIQUE_ID50_TEXT,130, 102, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_SOFTWARE_VER50_TEXT,130, 134, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_FRA_UNIT50_TEXT,130, 166, 100, 60, 0, 0x0, 0 },
	{ BUTTON_CreateIndirect,   0,  ID_BTN_50_CAL, 250, 140, 90, 45, 0, 0x0, 0 },

	{ TEXT_CreateIndirect,     0,  ID_TEXT_SENSOR1000,10, 250, 100, 48, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_MODBUS_BAT,20, 280, 100, 60, 0, 0x0, 0 },
	{ EDIT_CreateIndirect,     0,  ID_EDIT_MODBUS_1000PPM,125, 272, 40, 35, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_SENSOR_TYPE1000,20, 315, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_UNIQUE_ID1000,20, 345, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_SOFTWARE_VER1000,20, 375, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_FRA_UNIT1000,20, 405, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_ONLINESTA1000,200, 280, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_SENSOR_TYPE1000_TEXT,130, 315, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_UNIQUE_ID1000_TEXT,130, 345, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_SOFTWARE_VER1000_TEXT,130, 385, 100, 60, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_FRA_UNIT1000_TEXT,130, 405, 100, 60, 0, 0x0, 0 },
	{ BUTTON_CreateIndirect,   0,  ID_BTN_1000_CAL, 250, 380, 90, 45, 0, 0x0, 0 },
};


//根据传感器不同状态显示不同LED颜色
void set_led_sta(IR_Handler_t* obj)
{
	    //判断50ppm传感器是否在线
			if(obj->is_IR_exist)
			{
				   //在线并超量程显示红灯 
					 if(obj->obtained_val.is_out_of_range)
					 {
						    if(obj->sensor_type==50)
								{
										GUI_SetColor(GUI_RED);
										GUI_FillCircle(320, 45,8); 
								}
								else if(obj->sensor_type==1000)
								{
										GUI_SetColor(GUI_RED);
										GUI_FillCircle(320, 290, 8);
								}
					 }
					 else
					 {
						    //处在启动阶段显示黄色
								if(obj->obtained_val.start_up_sta)
								{
											if(obj->sensor_type==50)
											{
													GUI_SetColor(GUI_YELLOW);
													GUI_FillCircle(320, 45,8); 
											}
											else if(obj->sensor_type==1000)
											{
													GUI_SetColor(GUI_YELLOW);
													GUI_FillCircle(320, 290, 8);
											}
								}
								//预热阶段显示棕色
								else if(obj->obtained_val.warm_up_sta)
								{
											if(obj->sensor_type==50)
											{
													GUI_SetColor(GUI_ORANGE);
													GUI_FillCircle(320, 45,8); 
											}
											else if(obj->sensor_type==1000)
											{
													GUI_SetColor(GUI_ORANGE);
													GUI_FillCircle(320, 290, 8);	
											}
								}
								//测量阶段没超量程显示绿灯
								else
								{
											if(obj->sensor_type==50)
											{
													GUI_SetColor(GUI_DARKGREEN);
													GUI_FillCircle(320,45,8); 
											}
											else if(obj->sensor_type==1000)
											{
													GUI_SetColor(GUI_DARKGREEN);
													GUI_FillCircle(320, 290, 8);
											}
								}
					 }
			}
			//不在线显示灰灯
			else
			{
					if(obj->sensor_type==50)
					{
							 GUI_SetColor(GUI_GRAY_9A);
							 GUI_FillCircle(320,45,8); 
					}
					else if(obj->sensor_type==1000)
					{
							 GUI_SetColor(GUI_GRAY_9A);
						   GUI_FillCircle(320, 290, 8);	
					}
			}
}


 


//设置sensor地址
void set_modbus_addr(struct IR_tag * ir_obj,uint8_t* addr)
{
	   if(ir_obj && addr)
		 {
				 ir_obj->device_add[0] = addr[0];
	       ir_obj->device_add[1] = addr[1];
		 }
}

/*设备设置页面回调函数*/
static void _cb_device(WM_MESSAGE*pMsg)
{
	static msg_mq_data_t  msg; 
	static int     NCode;
	static int     Id;
  static char acBuffer[32];
	static char edit_buff[32];
	static char write_buff[32];
	static uint8_t addr[3];
	static uint16_t addr_50ppm=0;
	static uint16_t addr_1000ppm=0;
	static uint16_t data=0;
	long deci=0,decii=0;
	static rt_bool_t get_50ppm_info = RT_TRUE;
	static rt_bool_t get_1000ppm_info = RT_TRUE;
	switch (pMsg->MsgId)
	{
		case WM_PAINT:
			//划线
			GUI_SetPenSize(1);
		  GUI_SetColor(GUI_GRAY_E7);
      GUI_FillRoundedRect(3, 23, 340, 190, 5);
			//划线
			GUI_SetPenSize(1);
		  GUI_SetColor(GUI_GRAY_E7);
      GUI_FillRoundedRect(3, 270, 340, 430, 5); 
			//如果50ppm传感器在线更新传感器信息到界面，同时显示状态颜色为绿色，并使能校准按钮和加热按钮
			if(is_50ppm_sensor_exist())
			{
					//根据传感器状态显示屏幕LED指示灯颜色
					set_led_sta(get_ir1_handler()); 
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR_TYPE50_TEXT),Get_sensor_type(get_ir1_handler()));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_UNIQUE_ID50_TEXT), Get_sensor_ID(get_ir1_handler()));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SOFTWARE_VER50_TEXT),Get_sensor_ver(get_ir1_handler()));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FRA_UNIT50_TEXT),Get_sensor_fra_unit(get_ir1_handler()));
					WM_EnableWindow(WM_GetDialogItem(pMsg->hWin, ID_BTN_50_CAL));
					if(get_50ppm_info)
					{
							 get_50ppm_info = RT_FALSE;
							 set_range_type(_50_PPM);
							 set_ir_ops(GET_INFO);
					}
			}
			else//如果50ppm传感器不在线，不显示传感器信息到界面，同时显示状态颜色为灰色，并禁止校准按钮和加热按钮，发送取消加热到从机取消加热
			{
					set_led_sta(get_ir1_handler());
					get_50ppm_info = RT_TRUE;
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR_TYPE50_TEXT),  "         ");
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_UNIQUE_ID50_TEXT),    "         ");
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SOFTWARE_VER50_TEXT), "         ");
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FRA_UNIT50_TEXT),     "         ");
					WM_DisableWindow(WM_GetDialogItem(pMsg->hWin, ID_BTN_50_CAL));
			}
			//如果1000ppm传感器在线更新传感器信息到界面，同时显示状态颜色为绿色，并使能校准按钮和加热按钮
			if(is_1000ppm_sensor_exist())
			{
					set_led_sta(get_ir2_handler()); 
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR_TYPE1000_TEXT),Get_sensor_type(get_ir2_handler()));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_UNIQUE_ID1000_TEXT), Get_sensor_ID(get_ir2_handler()));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SOFTWARE_VER1000_TEXT),Get_sensor_ver(get_ir2_handler()));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FRA_UNIT1000_TEXT),Get_sensor_fra_unit(get_ir2_handler()));
					WM_EnableWindow(WM_GetDialogItem(pMsg->hWin, ID_BTN_1000_CAL)); 
					if(get_1000ppm_info)
					{
							 get_1000ppm_info = RT_FALSE;
							 set_range_type(_1000_PPM);
							 set_ir_ops(GET_INFO);
					}
			}
			else//如果1000ppm传感器不在线，不显示传感器信息到界面，同时显示状态颜色为灰色，并禁止校准按钮和加热按钮，发送取消加热到从机取消加热
			{
					set_led_sta(get_ir2_handler()); 
					get_1000ppm_info = RT_TRUE; 
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR_TYPE1000_TEXT), "          ");
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_UNIQUE_ID1000_TEXT),   "          ");
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SOFTWARE_VER1000_TEXT),"          ");
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FRA_UNIT1000_TEXT),    "          ");
					WM_DisableWindow(WM_GetDialogItem(pMsg->hWin, ID_BTN_1000_CAL));
			} 
			break;
		case WM_TIMER:
			if((get_win_index()==1)&&(get_page_index()==device_page)&&(get_ir_ops()==MAIN_PAGE))
			{
				    //传感器modbus地址设置是否开启
					  if(change_add_sta)
						{
								WM_EnableWindow(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_50PPM));
								WM_EnableWindow(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_1000PPM));
						}
						else
						{
								WM_DisableWindow(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_50PPM)); 
								WM_DisableWindow(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_1000PPM));
						}
						
						//检查50ppm modbus地址是否被用户修改，如果被修改，则将新地址保存到EEPROM
						EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_50PPM), edit_buff, 4); 
						data = atoi(edit_buff);
						
						if(addr_50ppm != data)
						{
								rt_kprintf("50 ppm modbus set addr dec:%d\n",data);
								addr_50ppm = data;
								//输入有性判定
								if((addr_50ppm < 255) && (addr_50ppm > 0))
								{
										rt_kprintf("addr_50ppm dec:%d\n",addr_50ppm);
										addr_50ppm = data;
										rt_memset(addr,0,3);
										sprintf((char*)addr,"%X",data);  //传感器的地址务必要大写，小写的传感器无法识别！！！
										//rt_kprintf("input addr hex:%s\n",addr);
										if(eeprom_i2c_write(IR50PPM_ADDR,addr,2)==RT_EOK)
										{
												rt_memset(addr,0,3);
												if(eeprom_i2c_read(IR50PPM_ADDR,2,addr)==RT_EOK)
												{
														//rt_kprintf("addr read out hex:%s\n",addr);
														long dec = strtol((char*)addr, NULL, 16);
														rt_memset(write_buff,'0',sizeof(write_buff)/sizeof(write_buff[0]));
														sprintf(write_buff,"%ld",dec);
														//rt_kprintf("addr read out dec:%s\n",write_buff);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_50PPM),write_buff);
														set_modbus_addr(get_ir1_handler(),addr);
														set_range_type(_50_PPM); 
														set_ir_ops(GET_INFO);
												}
										}
								}
								else
								{
										msg.WIN_ID = WM_GetParent(pMsg->hWin);
										GUI_LANG_GetTextBuffered(MUL_INVALID_INPUT_122, msg.msg, sizeof(msg.msg)); 
										rt_mq_send(get_msg_mq(),&msg,sizeof(msg));
								}
						}
						
						//检查1000ppm地址是否被用户修改，如果被修改，则将新地址保存到EEPROM
						EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_1000PPM), edit_buff, 4); 
						data = atoi(edit_buff);
						if(addr_1000ppm != data)
						{
								addr_1000ppm = data;
								//输入有性判定
								if((data > 0) && (data < 255))
								{
										addr_1000ppm = data;
										rt_memset(addr,0,3);
										sprintf((char*)addr,"%X",data);  //传感器的地址务必要大写，小写的传感器无法识别！！！
										if(eeprom_i2c_write(IR1000PPM_ADDR,addr,2)==RT_EOK)
										{
												 rt_memset(addr,0,3);
												if(eeprom_i2c_read(IR1000PPM_ADDR,2,addr)==RT_EOK)
												{
														long dec = strtol((char*)addr, NULL, 16);
														rt_memset(write_buff,'0',sizeof(write_buff)/sizeof(write_buff[0]));
														sprintf(write_buff,"%ld",dec);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_1000PPM),write_buff);
														set_modbus_addr(get_ir2_handler(),addr);
														set_range_type(_1000_PPM);
														set_ir_ops(GET_INFO);
												}
										}
								}
								else
								{
										msg.WIN_ID = WM_GetParent(pMsg->hWin);
										GUI_LANG_GetTextBuffered(MUL_INVALID_INPUT_122, msg.msg, sizeof(msg.msg)); 
										rt_mq_send(get_msg_mq(),&msg,sizeof(msg));
								}
						} 
			      WM_InvalidateWindow(pMsg->hWin);
			}
			WM_RestartTimer(pMsg->Data.v,1000);
			break;
		  case WM_INIT_DIALOG:
    			//TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR50), GUI_TA_VCENTER | GUI_TA_HCENTER);
			    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR50),&GUI_Fontml_yahei_24);
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR50), "#1");
					 
					GUI_LANG_GetTextBuffered(MUL_ADDR_24, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_MODBUS_SENSOR), acBuffer);
					 
					EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_50PPM), 3);
					EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_50PPM), GUI_TA_VCENTER | GUI_TA_HCENTER);
			    EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_50PPM), 500, 1); 
			    rt_memset(addr,0,3);
			    get_modbus_addr(get_ir1_handler(),addr);
			    deci = strtol((char*)addr, NULL, 16);
			    addr_50ppm = deci;
			    rt_sprintf(write_buff,"%d",deci);
					EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_50PPM), write_buff);
			    WM_DisableWindow(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_50PPM)); 

			    //设置Modbus地址编辑框属性 
					EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_1000PPM), 3);
					EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_1000PPM), GUI_TA_VCENTER | GUI_TA_HCENTER);
					EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_1000PPM), 500, 1); 
				  rt_memset(addr,0,3);
			    get_modbus_addr(get_ir2_handler(),addr);
				  decii = strtol((char*)addr, NULL, 16);
			    addr_1000ppm = decii;
			    rt_sprintf(write_buff,"%d",decii);
					EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_1000PPM),write_buff);
					WM_DisableWindow(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_1000PPM));
					
			    GUI_LANG_GetTextBuffered(MUL_ONLINE_STATUS_71, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ONLINESTA50), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_MODEL_67, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR_TYPE50), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_ID_68, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_UNIQUE_ID50), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_VERSION_69, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SOFTWARE_VER50), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_UNIT_52, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FRA_UNIT50), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_CAL_64, acBuffer, sizeof(acBuffer));
					BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BTN_50_CAL), acBuffer);
					//设置1000ppm标题
					//TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR1000), GUI_TA_VCENTER | GUI_TA_HCENTER);
					TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR1000),&GUI_Fontml_yahei_24);
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR1000), "#2");
					GUI_LANG_GetTextBuffered(MUL_ONLINE_STATUS_71, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ONLINESTA1000), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_ADDR_24, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_MODBUS_BAT), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_MODEL_67, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR_TYPE1000), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_ID_68, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_UNIQUE_ID1000), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_VERSION_69, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SOFTWARE_VER1000), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_UNIT_52, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FRA_UNIT1000), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_CAL_64, acBuffer, sizeof(acBuffer));
					BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BTN_1000_CAL), acBuffer);
					WM_CreateTimer(WM_GetClientWindow(pMsg->hWin),11,500,1);
					break;
				case APP_SETLANG:
					GUI_LANG_GetTextBuffered(MUL_WARM_UP_99, acBuffer, sizeof(acBuffer));
					BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BTN_1000PPM_HEATER), acBuffer);
				  GUI_LANG_GetTextBuffered(MUL_WARM_UP_99, acBuffer, sizeof(acBuffer));
					BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BTN_50PPM_HEATER), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_ONLINE_STATUS_71, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ONLINESTA1000), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_ONLINE_STATUS_71, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ONLINESTA50), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_ADDR_24, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_MODBUS_SENSOR), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_MODEL_67, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR_TYPE50), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_ID_68, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_UNIQUE_ID50), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_VERSION_69, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SOFTWARE_VER50), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_UNIT_52, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FRA_UNIT50), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_CAL_64, acBuffer, sizeof(acBuffer));
					BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BTN_50_CAL), acBuffer);
							
					GUI_LANG_GetTextBuffered(MUL_ADDR_24, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_MODBUS_BAT), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_MODEL_67, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SENSOR_TYPE1000), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_ID_68, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_UNIQUE_ID1000), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_VERSION_69, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SOFTWARE_VER1000), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_UNIT_52, acBuffer, sizeof(acBuffer));
					TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FRA_UNIT1000), acBuffer);
					GUI_LANG_GetTextBuffered(MUL_CAL_64, acBuffer, sizeof(acBuffer));
					BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BTN_1000_CAL), acBuffer);
					
		    	break;
		case WM_NOTIFY_PARENT:
					/*  */
					Id = WM_GetId(pMsg->hWinSrc);
					/* */
					NCode = pMsg->Data.v;
					switch (Id)
					{
						case ID_EDIT_MODBUS_50PPM:
										switch (NCode)
										{
												case WM_NOTIFICATION_CLICKED:
																EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_50PPM), edit_buff, 5);
																set_edit_val_to_numpad(edit_buff);
																show_num_pad(WM_GetClientWindow(pMsg->hWin), WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_50PPM),10,40);
																break;
												default:break;
										}
										break;
						case ID_EDIT_MODBUS_1000PPM:
										switch (NCode)
										{
												case WM_NOTIFICATION_CLICKED:
													EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_1000PPM), edit_buff, 6);
													set_edit_val_to_numpad(edit_buff);
													show_num_pad(WM_GetClientWindow(pMsg->hWin), WM_GetDialogItem(pMsg->hWin, ID_EDIT_MODBUS_1000PPM),10,40);
													break;
												default:break;
										}
										break;
							case ID_BTN_50_CAL:
										switch (NCode)
										{
												case WM_NOTIFICATION_CLICKED:
																calibration_page = _50ppm_cal;  //用于标记在登录界面密码输入正确以后创建50ppm校准窗口还是1000ppm窗口
																create_login_page(pMsg->hWin,NULL);
																break;
												default:break;
										}
										break;
							case ID_BTN_1000_CAL:
										switch (NCode)
										{
											case WM_NOTIFICATION_CLICKED:
															calibration_page = _1000ppm_cal;//用于标记在登录界面密码输入正确以后创建50ppm校准窗口还是1000ppm窗口
															create_login_page(pMsg->hWin,NULL);
															break;
											default:break;
										}
										break;	
							default:
								break;
					}
				default:
					WM_DefaultProc(pMsg);
					break;
			}
}



//创建设备设置页面
GUI_HWIN create_device_page(GUI_HWIN win,void* para)
{
			return GUI_CreateDialogBox(_aDialog_device_Create, GUI_COUNTOF(_aDialog_device_Create), _cb_device, win, 0, 0);
}
