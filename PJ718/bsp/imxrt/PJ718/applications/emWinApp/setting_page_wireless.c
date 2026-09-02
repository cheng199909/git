#include "public.h"
#include "DIALOG.h"
#include "string.h"
#include "NUMPAD.h"
#include "eeprom.h"
#include "parameter.h"
#include <stdlib.h>
#include <stdio.h>
#include "modbus.h"
#include "pid-board.h"
#include "IR_app.h"
#include "drv_rtc_rx8010.h" 
#include "A39-T433A21S1a.h"
#include "lcd_emwin_app.h"


/*************************外部变量及函数引用**************************/
extern  rt_bool_t get_measuring_sta(void);
extern  Lora_Config_t lora_val; 
extern  Lora_Config_t Lora_default_config;
extern  uint8_t get_win_index(void);
extern  setting_page_index get_page_index(void);

/*************************本地变量及函数引用**************************/
static uint8_t msg_flag = 0;

void set_msg_flag(uint8_t val)
{
		msg_flag = val;
}


#define ID_WINDOW_WIRELESS           		(GUI_ID_USER + 0xD1)
#define ID_TEXT_LOCAL_GROUP_NO       		(GUI_ID_USER + 0xD2)   
#define ID_TEXT_LOCAL_ADDRESS        		(GUI_ID_USER + 0xD3)   
#define ID_TEXT_TARGET_GROUP_NO      		(GUI_ID_USER + 0xD4)   
#define ID_TEXT_TARGET_ADDRESS       		(GUI_ID_USER + 0xD5)   
#define ID_TEXT_CHANNEL              		(GUI_ID_USER + 0xD6)   
#define ID_TEXT_AIR_SPEED            		(GUI_ID_USER + 0xD7)   
#define ID_TEXT_TRANSMITTING_POWER   		(GUI_ID_USER + 0xD8) 
#define ID_TEXT_WIRELESS_SET_OK      		(GUI_ID_USER + 0xD9)  
#define ID_TEXT_TIP_LOCAL_GROUP_NO   		(GUI_ID_USER + 0xDA)  
#define ID_TEXT_TIP_LOCAL_ADDRESS    		(GUI_ID_USER + 0xDB)  
#define ID_TEXT_TIP_TARGET_GROUP_NO  		(GUI_ID_USER + 0xDE)  
#define ID_TEXT_TIP_TARGET_ADDRESS  		(GUI_ID_USER + 0xDF) 
#define ID_TEXT_TIP_CHANNEL          		(GUI_ID_USER + 0xE0) 
#define ID_TEXT_TIP_AIRSPEED         		(GUI_ID_USER + 0xE1)
#define ID_TEXT_TIP_TRANSMITTING_POWER  (GUI_ID_USER + 0xE2)
#define ID_EDIT_LOCAL_GROUP_NO          (GUI_ID_USER + 0xE3)
#define ID_EDIT_LOCAL_ADDRESS           (GUI_ID_USER + 0xE4)
#define ID_EDIT_TARGET_GROUP_NO         (GUI_ID_USER + 0xE5) 
#define ID_EDIT_TARGET_ADDRESS          (GUI_ID_USER + 0xE6)
#define ID_EDIT_AIR_SPEED               (GUI_ID_USER + 0xE7)
#define ID_EDIT_TRANSMITTING_POWER      (GUI_ID_USER + 0xE8)
#define ID_EDIT_CHANNEL                 (GUI_ID_USER + 0xE9)
#define ID_BUTTON_WIRELESS_OK           (GUI_ID_USER + 0xEA)
#define ID_BUTTON_WIRELESS_RESTORE      (GUI_ID_USER + 0xEB)
//无线设置资源
static const GUI_WIDGET_CREATE_INFO _aDialog_Wireless_Create[] =
{
    { WINDOW_CreateIndirect, 0, ID_WINDOW_WIRELESS, 118,30, 345, 430 },
		//本地组号
		{ TEXT_CreateIndirect, 0, ID_TEXT_LOCAL_GROUP_NO,    10, 15,  80, 30, 0, 0x0, 0 },
		{ EDIT_CreateIndirect, 0, ID_EDIT_LOCAL_GROUP_NO,    12, 43, 80, 30, 0, 0x0, 0 },
		{ TEXT_CreateIndirect, 0, ID_TEXT_TIP_LOCAL_GROUP_NO,10, 82, 80, 30, 0, 0x0, 0 },
		//本地地址
		{ TEXT_CreateIndirect, 0, ID_TEXT_LOCAL_ADDRESS,      130, 15, 90, 30, 0, 0x0, 0 },
		{ EDIT_CreateIndirect, 0, ID_EDIT_LOCAL_ADDRESS,      130, 43,80, 30, 0, 0x0, 0 },
		{ TEXT_CreateIndirect, 0, ID_TEXT_TIP_LOCAL_ADDRESS,  130, 82,80, 30, 0, 0x0, 0 },
    //发射功率
		{ TEXT_CreateIndirect, 0, ID_TEXT_TRANSMITTING_POWER,      250, 15, 80,30, 0, 0x0, 0 },
		{ EDIT_CreateIndirect, 0, ID_EDIT_TRANSMITTING_POWER,      250, 43,80,30, 0, 0x0, 0 },
		{ TEXT_CreateIndirect, 0, ID_TEXT_TIP_TRANSMITTING_POWER,  250, 82,80,30, 0, 0x0, 0 },
		//目标组号
		{ TEXT_CreateIndirect, 0, ID_TEXT_TARGET_GROUP_NO,     10, 120, 80, 30, 0, 0x0, 0 },
		{ EDIT_CreateIndirect, 0, ID_EDIT_TARGET_GROUP_NO,     12, 148, 80, 30, 0, 0x0, 0 },
		{ TEXT_CreateIndirect, 0, ID_TEXT_TIP_TARGET_GROUP_NO, 10, 185, 80, 30, 0, 0x0, 0 },
		//目标地址
		{ TEXT_CreateIndirect, 0, ID_TEXT_TARGET_ADDRESS,     130, 120, 90, 30, 0, 0x0, 0 },
		{ EDIT_CreateIndirect, 0, ID_EDIT_TARGET_ADDRESS,     130, 148, 80, 30, 0, 0x0, 0 },
		{ TEXT_CreateIndirect, 0, ID_TEXT_TIP_TARGET_ADDRESS, 130, 185, 80, 30, 0, 0x0, 0 },
    //信道
		{ TEXT_CreateIndirect, 0, ID_TEXT_CHANNEL,           250, 120, 80,30, 0, 0x0,0 },
		{ EDIT_CreateIndirect, 0, ID_EDIT_CHANNEL,           250, 148, 80,30, 0, 0x0, 0 },
		{ TEXT_CreateIndirect, 0, ID_TEXT_TIP_CHANNEL,       250, 185, 80,30, 0, 0x0, 0 },
		//空速
		{ TEXT_CreateIndirect, 0, ID_TEXT_AIR_SPEED,         10, 225, 80, 30, 0, 0x0, 0 },
		{ EDIT_CreateIndirect, 0, ID_EDIT_AIR_SPEED,         12, 253, 80, 30, 0, 0x0, 0 },
		{ TEXT_CreateIndirect, 0, ID_TEXT_TIP_AIRSPEED,      10, 292, 80, 30, 0, 0x0, 0 },
		//确认按钮
		{ BUTTON_CreateIndirect, 0,ID_BUTTON_WIRELESS_RESTORE ,100,360, 80, 50, 0, 0x0,0},
		//恢复
		{ BUTTON_CreateIndirect, 0, ID_BUTTON_WIRELESS_OK,     230,360,80, 50, 0, 0x0,0},
};


#if 1
//无线设置回调函数
static void _cbDialog_wireless(WM_MESSAGE* pMsg)
{
	  static msg_mq_data_t  msg;
	  static uint8_t local_group_no = 0;
	  static uint8_t local_address= 0;
	  static uint8_t target_group_no = 0;
	  static uint8_t target_address = 0;
	  static uint8_t transmitting_power = 0;
	  static uint8_t air_speed = 0;
	  static uint8_t channel = 0;
		static int     NCode;
		static int     Id;  
		static char acBuffer[64];
		static int16_t val_data;
    switch (pMsg->MsgId)
    {
        case WM_PAINT:
            break;
        case WM_TIMER:
					  if((get_win_index()==1)&&(get_page_index()==lora_page)&&(get_ir_ops()==MAIN_PAGE))
						{
								 switch(msg_flag)
									{
												case 1:
													     msg_flag = 0;
													     msg.WIN_ID = WM_GetParent(pMsg->hWin);
															 GUI_LANG_GetTextBuffered(MUL_SET_SUCCESSFULLY_120, msg.msg, sizeof(msg.msg)); 
															 rt_mq_send(get_msg_mq(),&msg,sizeof(msg));
															 break;
												case 2:
															 msg_flag = 0;
												       msg.WIN_ID = WM_GetParent(pMsg->hWin);
										           GUI_LANG_GetTextBuffered(MUL_SET_FAILED_121, msg.msg, sizeof(msg.msg)); 
										           rt_mq_send(get_msg_mq(),&msg,sizeof(msg)); 
															 break;
												default:break;
									}
									//获取本地组号数据
									EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_GROUP_NO),acBuffer,4);
									val_data = atoi(acBuffer);
									if(local_group_no!= val_data)
									{
												if(val_data>=1 && val_data<=255)
												{
														local_group_no = val_data;
														sprintf(acBuffer,"%d",val_data);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_GROUP_NO),acBuffer);
												}
												else
												{
													  msg.WIN_ID = pMsg->hWin;
										        GUI_LANG_GetTextBuffered(MUL_INVALID_INPUT_122, msg.msg, sizeof(msg.msg)); 
										        rt_mq_send(get_msg_mq(),&msg,sizeof(msg)); 
														sprintf(acBuffer,"%d",local_group_no);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_GROUP_NO),acBuffer);
												}
									}
									
									//获取本地地址数据
									EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_ADDRESS), acBuffer, 4);
									val_data = atoi(acBuffer);
									if(local_address!= val_data)
									{
												if(val_data>=1 && val_data<=255)
												{
														local_address = val_data;
														sprintf(acBuffer,"%d",val_data);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_ADDRESS),acBuffer);
												}
												else
												{
														msg.WIN_ID = pMsg->hWin;
										        GUI_LANG_GetTextBuffered(MUL_INVALID_INPUT_122, msg.msg, sizeof(msg.msg)); 
										        rt_mq_send(get_msg_mq(),&msg,sizeof(msg)); 
														sprintf(acBuffer,"%d",local_address);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_ADDRESS),acBuffer);
												}
									}
									
									//获取目标组号数据
									EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_GROUP_NO), acBuffer,4);
									val_data = atoi(acBuffer);
									if(target_group_no!= val_data)
									{
												if(val_data>=1 && val_data<=255)
												{
														target_group_no = val_data;
														sprintf(acBuffer,"%d",val_data);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_GROUP_NO),acBuffer);
												}
												else
												{
														msg.WIN_ID = pMsg->hWin;
										        GUI_LANG_GetTextBuffered(MUL_INVALID_INPUT_122, msg.msg, sizeof(msg.msg)); 
										        rt_mq_send(get_msg_mq(),&msg,sizeof(msg)); 
														sprintf(acBuffer,"%d",target_group_no);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_GROUP_NO),acBuffer);
												}
									}
									
									//获取目标地址数据
									EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_ADDRESS), acBuffer,4);
									val_data = atoi(acBuffer);
									if(target_address!= val_data)
									{
												if(val_data>=1 && val_data<=255)
												{
														target_address = val_data;
														sprintf(acBuffer,"%d",val_data);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_ADDRESS),acBuffer);
												}
												else
												{
														msg.WIN_ID = pMsg->hWin;
										        GUI_LANG_GetTextBuffered(MUL_INVALID_INPUT_122, msg.msg, sizeof(msg.msg)); 
										        rt_mq_send(get_msg_mq(),&msg,sizeof(msg)); 
														sprintf(acBuffer,"%d",target_address);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_ADDRESS),acBuffer);
												}
									}
									
									//获取空速数据
									EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_AIR_SPEED), acBuffer,2);
									val_data = atoi(acBuffer);
									if(air_speed!= val_data)
									{
												if(val_data>=2 && val_data<=7)
												{
														air_speed = val_data;
														sprintf(acBuffer,"%d",val_data);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_AIR_SPEED),acBuffer);
												}
												else
												{
														msg.WIN_ID = pMsg->hWin;
										        GUI_LANG_GetTextBuffered(MUL_INVALID_INPUT_122, msg.msg, sizeof(msg.msg)); 
										        rt_mq_send(get_msg_mq(),&msg,sizeof(msg)); 
														sprintf(acBuffer,"%d",air_speed);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_AIR_SPEED),acBuffer);
												}
									}
									
									//获取发射功率数据
									EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TRANSMITTING_POWER), acBuffer,2);
									val_data = atoi(acBuffer);
									if(transmitting_power!= val_data)
									{
												if(val_data>=0 && val_data<=3)
												{
														transmitting_power = val_data;
														sprintf(acBuffer,"%d",val_data);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TRANSMITTING_POWER),acBuffer);
												}
												else
												{
														msg.WIN_ID = pMsg->hWin;
										        GUI_LANG_GetTextBuffered(MUL_INVALID_INPUT_122, msg.msg, sizeof(msg.msg)); 
										        rt_mq_send(get_msg_mq(),&msg,sizeof(msg)); 
														sprintf(acBuffer,"%d",transmitting_power);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TRANSMITTING_POWER),acBuffer);
												}
									}

									//获取信道数据
									EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CHANNEL), acBuffer,3);
									val_data = atoi(acBuffer);
									if(channel!= val_data)
									{
												if(val_data>=0 && val_data<=31)
												{
														channel = val_data;
														sprintf(acBuffer,"%d",val_data);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CHANNEL),acBuffer);
												}
												else
												{
														msg.WIN_ID = pMsg->hWin;
										        GUI_LANG_GetTextBuffered(MUL_INVALID_INPUT_122, msg.msg, sizeof(msg.msg)); 
										        rt_mq_send(get_msg_mq(),&msg,sizeof(msg)); 
														sprintf(acBuffer,"%d",channel);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CHANNEL),acBuffer);
												}
									}
						}
            WM_RestartTimer(pMsg->Data.v,500);
            break;

        case WM_INIT_DIALOG:
					  /******************文本标题设置************************/
					  //本机组号 
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LOCAL_GROUP_NO),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LOCAL_GROUP_NO), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_LOCAL_GROUP_NO_113, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LOCAL_GROUP_NO), acBuffer);
				    //提示本机组号设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_LOCAL_GROUP_NO),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_LOCAL_GROUP_NO), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_LOCAL_GROUP_NO), "(1~255)");
				    //本机地址
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LOCAL_ADDRESS),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LOCAL_ADDRESS), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_LOCAL_ADD_112, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LOCAL_ADDRESS), acBuffer);
				    //提示本机地址设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_LOCAL_ADDRESS),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_LOCAL_ADDRESS), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_LOCAL_ADDRESS), "(1~255)");
				    //发射功率
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TRANSMITTING_POWER),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TRANSMITTING_POWER), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_TRANSMITTING_POWER_119, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TRANSMITTING_POWER), acBuffer); 
				    //提示发射功率设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TRANSMITTING_POWER),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TRANSMITTING_POWER), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TRANSMITTING_POWER), "(0~3)");
				    //目标组号
						TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TARGET_GROUP_NO),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TARGET_GROUP_NO), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_TARGET_GROUP_NO_115, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TARGET_GROUP_NO), acBuffer);
						//提示目标组号设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TARGET_GROUP_NO),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TARGET_GROUP_NO), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TARGET_GROUP_NO), "(1~255)");
						
				    //目标地址
						TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TARGET_ADDRESS),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TARGET_ADDRESS), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_TARGET_ADD_NO_114, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TARGET_ADDRESS), acBuffer);
						//提示目标地址设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TARGET_ADDRESS),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TARGET_ADDRESS), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TARGET_ADDRESS), "(1~255)");
						
				    //信道
						TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_CHANNEL),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_CHANNEL), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_CHANNEL_117, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_CHANNEL), acBuffer);  
						//提示信道设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_CHANNEL),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_CHANNEL), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_CHANNEL), "(0~31)");
						
				    //空速
						TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_AIR_SPEED),GUI_TA_CENTER);
						TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_AIR_SPEED), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_AIR_SPEED_118, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_AIR_SPEED), acBuffer); 
						//提示空速设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_AIRSPEED),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_AIRSPEED), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_AIRSPEED), "(2~7)");

						//设置按钮语言
						BUTTON_SetFont(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_WIRELESS_OK), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_OK_20, acBuffer, sizeof(acBuffer));
						BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_WIRELESS_OK), acBuffer);
						
						/******************编辑框设置************************/
						EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_GROUP_NO),&GUI_Fontml_yahei_24); 
						EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_GROUP_NO), GUI_TA_VCENTER | GUI_TA_HCENTER);
						EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_GROUP_NO),3);
						EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_GROUP_NO),500,1);
						sprintf(acBuffer,"%d",lora_val.local_group_No);
						local_group_no = lora_val.local_group_No;
						EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_GROUP_NO),acBuffer);
						
						EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_ADDRESS),&GUI_Fontml_yahei_24); 
						EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_ADDRESS), GUI_TA_VCENTER | GUI_TA_HCENTER);
						EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_ADDRESS),3);
						EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_ADDRESS),500,1);
						sprintf(acBuffer,"%d",lora_val.local_addr);
						local_address = lora_val.local_addr;
						EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_ADDRESS),acBuffer);
						
						EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_GROUP_NO),&GUI_Fontml_yahei_24); 
						EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_GROUP_NO), GUI_TA_VCENTER | GUI_TA_HCENTER);
						EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_GROUP_NO),3);
						EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_GROUP_NO),500,1);
						sprintf(acBuffer,"%d",lora_val.target_group_No);
						target_group_no = lora_val.target_group_No;
						EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_GROUP_NO),acBuffer);
						
						EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_ADDRESS),&GUI_Fontml_yahei_24); 
						EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_ADDRESS), GUI_TA_VCENTER | GUI_TA_HCENTER);
						EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_ADDRESS),3);
						EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_ADDRESS),500,1);
						sprintf(acBuffer,"%d",lora_val.target_addr);
						target_address = lora_val.target_addr;
						EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_ADDRESS),acBuffer);
						
						EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_AIR_SPEED),&GUI_Fontml_yahei_24); 
						EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_AIR_SPEED), GUI_TA_VCENTER | GUI_TA_HCENTER);
						EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_AIR_SPEED),1);
						EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_AIR_SPEED),500,1);
						sprintf(acBuffer,"%d",lora_val.Air_Speed);
						air_speed = lora_val.Air_Speed;
						EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_AIR_SPEED),acBuffer);
						
						EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TRANSMITTING_POWER),&GUI_Fontml_yahei_24); 
						EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TRANSMITTING_POWER), GUI_TA_VCENTER | GUI_TA_HCENTER);
						EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TRANSMITTING_POWER),1);
						EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TRANSMITTING_POWER),500,1);
						sprintf(acBuffer,"%d",lora_val.Transmitting_Power);
						transmitting_power = lora_val.Transmitting_Power;
						EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TRANSMITTING_POWER),acBuffer);
						
						EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CHANNEL),&GUI_Fontml_yahei_24); 
						EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CHANNEL), GUI_TA_VCENTER | GUI_TA_HCENTER);
						EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CHANNEL),2);
						EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CHANNEL),500,2);
						sprintf(acBuffer,"%d",lora_val.Channel);
						channel = lora_val.Channel;
						EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CHANNEL),acBuffer);
						BUTTON_SetBitmapEx(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_WIRELESS_RESTORE),BUTTON_BI_UNPRESSED,&bmreset,25,8);
					  WM_CreateTimer(pMsg->hWin, 13, 1000, 1);
            break;
        case APP_SETLANG:
             //本机组号 
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LOCAL_GROUP_NO),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LOCAL_GROUP_NO), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_LOCAL_GROUP_NO_113, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LOCAL_GROUP_NO), acBuffer);
				    //提示本机组号设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_LOCAL_GROUP_NO),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_LOCAL_GROUP_NO), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_LOCAL_GROUP_NO), "(1~255)");
				    //本机地址
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LOCAL_ADDRESS),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LOCAL_ADDRESS), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_LOCAL_ADD_112, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LOCAL_ADDRESS), acBuffer);
				    //提示本机地址设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_LOCAL_ADDRESS),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_LOCAL_ADDRESS), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_LOCAL_ADDRESS), "(1~255)");
				    //发射功率
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TRANSMITTING_POWER),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TRANSMITTING_POWER), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_TRANSMITTING_POWER_119, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TRANSMITTING_POWER), acBuffer); 
				    //提示发射功率设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TRANSMITTING_POWER),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TRANSMITTING_POWER), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TRANSMITTING_POWER), "(0~3)");
				    //目标组号
						TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TARGET_GROUP_NO),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TARGET_GROUP_NO), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_TARGET_GROUP_NO_115, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TARGET_GROUP_NO), acBuffer);
						//提示目标组号设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TARGET_GROUP_NO),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TARGET_GROUP_NO), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TARGET_GROUP_NO), "(1~255)");
						
				    //目标地址
						TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TARGET_ADDRESS),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TARGET_ADDRESS), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_TARGET_ADD_NO_114, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TARGET_ADDRESS), acBuffer);
						//提示目标地址设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TARGET_ADDRESS),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TARGET_ADDRESS), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_TARGET_ADDRESS), "(1~255)");
						
				    //信道
						TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_CHANNEL),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_CHANNEL), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_CHANNEL_117, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_CHANNEL), acBuffer);  
						//提示信道设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_CHANNEL),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_CHANNEL), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_CHANNEL), "(0~31)");
						
				    //空速
						TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_AIR_SPEED),GUI_TA_CENTER);
						TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_AIR_SPEED), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_AIR_SPEED_118, acBuffer, sizeof(acBuffer));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_AIR_SPEED), acBuffer); 
						//提示空速设置范围
				    TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_AIRSPEED),GUI_TA_CENTER);
				    TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_AIRSPEED), &GUI_Fontml_yahei_22);
				    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIP_AIRSPEED), "(2~7)");
						
						//设置按钮语言
						BUTTON_SetFont(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_WIRELESS_OK), &GUI_Fontml_yahei_22);
						GUI_LANG_GetTextBuffered(MUL_OK_20, acBuffer, sizeof(acBuffer));
						BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_WIRELESS_OK), acBuffer);
						
            break;
            
        case WM_NOTIFY_PARENT:
            Id = WM_GetId(pMsg->hWinSrc);
            NCode = pMsg->Data.v;
            switch (Id)
            {
								 case ID_BUTTON_WIRELESS_OK:
											switch (NCode)
											{
												case WM_NOTIFICATION_CLICKED:
													
													//获取本地组号数据
													EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_GROUP_NO),acBuffer,4);
													lora_val.local_group_No = atoi(acBuffer);
												  
												  //获取本地地址数据
													EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_ADDRESS), acBuffer, 4);
													lora_val.local_addr = atoi(acBuffer);
													
												  //获取目标组号数据
													EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_GROUP_NO), acBuffer,4);
													lora_val.target_group_No = atoi(acBuffer);
												  
													//获取目标地址数据
													EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_ADDRESS), acBuffer,4);
													lora_val.target_addr = atoi(acBuffer);

													//获取空速数据
													EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_AIR_SPEED), acBuffer,2);
													lora_val.Air_Speed = atoi(acBuffer);

                          //获取发射功率数据
													EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TRANSMITTING_POWER), acBuffer,2);
													lora_val.Transmitting_Power = atoi(acBuffer);

                          //获取信道数据
													EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CHANNEL), acBuffer,3);
													lora_val.Channel = atoi(acBuffer);

													lora_val.Packet_length = Lora_default_config.Packet_length;
													lora_val.working_mode = PASS_THROUGH;
													lora_val.mode = CONFIG_MODE;
													rt_thread_mdelay(100);
													
												  eeprom_i2c_write(LORA_CONFIG_ADDR,(uint8_t*)&lora_val,sizeof(lora_val)); 
													break;
											}
									    break;
								 case ID_EDIT_LOCAL_GROUP_NO:
												switch (NCode)
												{
														case WM_NOTIFICATION_CLICKED:
														EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_GROUP_NO), acBuffer,4);
														set_edit_val_to_numpad(acBuffer);
														show_num_pad(pMsg->hWin,WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_GROUP_NO),10,0); 
														break;
												}
												break;
									case ID_EDIT_LOCAL_ADDRESS:
												switch (NCode)
												{
														case WM_NOTIFICATION_CLICKED:
														EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_ADDRESS), acBuffer,4);
														set_edit_val_to_numpad(acBuffer);
														show_num_pad(pMsg->hWin, WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_ADDRESS),10,0); 	
														break;
													default:break;
												}
												break;
									case ID_EDIT_TARGET_GROUP_NO:
												switch (NCode)
												{
														case WM_NOTIFICATION_CLICKED:
														EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_GROUP_NO), acBuffer,4);
														set_edit_val_to_numpad(acBuffer);
														show_num_pad(pMsg->hWin,WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_GROUP_NO),10,0); 	 
														break;
												}
												break;
									case ID_EDIT_TARGET_ADDRESS:
												switch (NCode)
												{
														case WM_NOTIFICATION_CLICKED:
														EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_ADDRESS), acBuffer,4);
														set_edit_val_to_numpad(acBuffer);
														show_num_pad(pMsg->hWin,WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_ADDRESS),10,0); 	 
														break;
												}
												break;
									case ID_EDIT_AIR_SPEED:
												switch (NCode)
												{
														case WM_NOTIFICATION_CLICKED:
														EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_AIR_SPEED), acBuffer,2);
														set_edit_val_to_numpad(acBuffer);
														show_num_pad(pMsg->hWin,WM_GetDialogItem(pMsg->hWin, ID_EDIT_AIR_SPEED),10,0); 	  
														break;
												}
												break;	
								 case ID_EDIT_TRANSMITTING_POWER:
												switch (NCode)
												{
														case WM_NOTIFICATION_CLICKED:
														EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TRANSMITTING_POWER), acBuffer, 2);
														set_edit_val_to_numpad(acBuffer);
														show_num_pad(pMsg->hWin,WM_GetDialogItem(pMsg->hWin, ID_EDIT_TRANSMITTING_POWER),20,0); 	  
														break;
												}
												break;		
                 case ID_EDIT_CHANNEL:
												switch (NCode)
												{
														case WM_NOTIFICATION_CLICKED:
														EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CHANNEL), acBuffer,3);
														set_edit_val_to_numpad(acBuffer);
														show_num_pad(pMsg->hWin,WM_GetDialogItem(pMsg->hWin, ID_EDIT_CHANNEL),10,0); 	  
														break;
												}
												break;	
                 	case ID_BUTTON_WIRELESS_RESTORE:
												switch (NCode)
												{
														case WM_NOTIFICATION_CLICKED:
														sprintf(acBuffer,"%d",Lora_default_config.Transmitting_Power);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TRANSMITTING_POWER),acBuffer);
													 
														sprintf(acBuffer,"%d",Lora_default_config.Air_Speed);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_AIR_SPEED),acBuffer);
												
														sprintf(acBuffer,"%d",Lora_default_config.Channel);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CHANNEL),acBuffer);
												
														sprintf(acBuffer,"%d",Lora_default_config.local_addr);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_ADDRESS),acBuffer);
												
														sprintf(acBuffer,"%d",Lora_default_config.local_group_No);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_LOCAL_GROUP_NO),acBuffer);
												
														sprintf(acBuffer,"%d",Lora_default_config.target_addr);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_ADDRESS),acBuffer);
												
														sprintf(acBuffer,"%d",Lora_default_config.target_group_No);
														EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_TARGET_GROUP_NO),acBuffer);
														
														lora_val.Air_Speed = Lora_default_config.Air_Speed;
														lora_val.Channel = Lora_default_config.Channel;
														lora_val.local_addr = Lora_default_config.local_addr;
														lora_val.local_group_No = Lora_default_config.local_group_No;
														lora_val.target_addr = Lora_default_config.target_addr;
														lora_val.target_group_No = Lora_default_config.target_group_No;
														lora_val.Transmitting_Power = Lora_default_config.Transmitting_Power;
														lora_val.Packet_length = Lora_default_config.Packet_length;
														lora_val.working_mode = PASS_THROUGH;
														lora_val.mode = CONFIG_MODE;
													  eeprom_i2c_write(LORA_CONFIG_ADDR,(uint8_t*)&Lora_default_config,sizeof(Lora_default_config)); 
														break;
												}
												break;						
								 default:break;
						}
        default:
            WM_DefaultProc(pMsg);
            break;
    }
}
#endif


//创建无线设置页面
GUI_HWIN create_wireless_page(GUI_HWIN win,void* para)
{
			return GUI_CreateDialogBox(_aDialog_Wireless_Create, GUI_COUNTOF(_aDialog_Wireless_Create), _cbDialog_wireless, win, 0, 0);
}
