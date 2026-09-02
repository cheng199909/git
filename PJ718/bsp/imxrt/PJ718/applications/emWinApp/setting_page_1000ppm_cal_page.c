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
#include "lcd_emwin_app.h"
 
#include "i2c_devices.h"


/*************************外部变量及函数引用**************************/
extern   GUI_HWIN hWin_device;
extern   GUI_HWIN hWin_setting;
extern   uint8_t get_win_index(void);
extern   uint8_t cal_page;
extern   GUI_HWIN hWin_1000ppm_cal;
extern   setting_page_index get_page_index(void);
extern   void create_login_page(GUI_HWIN win,void* para);
extern   void set_page_index(setting_page_index val);
extern   uint8_t calibration_page;
extern   char* get_flowrate_ch(void);
extern   char* get_pipe_pressure_ch(void);
extern   struct rt_mailbox cal_mb;
extern   rt_bool_t get_measuring_sta(void);
/*************************本地变量及函数引用**************************/
static volatile rt_bool_t hide_1000ppm_cal_page = RT_FALSE;



#define ID_1000CAL_WIN                  (GUI_ID_USER + 0x90)
#define ID_BTN_RESET_SPAN_1000          (GUI_ID_USER + 0x91)
#define ID_BTN_RESET_ZERO_1000          (GUI_ID_USER + 0x92)
#define ID_TEXT_GAS_CON_1000            (GUI_ID_USER + 0x93)
#define ID_TEXT_GAS_CON_VAL_1000        (GUI_ID_USER + 0x94)
#define ID_TEXT_ZERO_STRENGTH_1000      (GUI_ID_USER + 0x95)
#define ID_TEXT_ZERO_STRENGTH_VAL_1000  (GUI_ID_USER + 0x96)
#define ID_TEXT_GAS_CON_SPAN_1000       (GUI_ID_USER + 0x97)
#define ID_TEXT_GAS_CON_SPAN_VAL_1000   (GUI_ID_USER + 0x98)
#define ID_TEXT_CAL_GAS_1000            (GUI_ID_USER + 0x99)		
#define ID_EDIT_CAL_GAS_1000            (GUI_ID_USER + 0x9A)
#define ID_TEXT_SPAN_REF_DEC_1000       (GUI_ID_USER + 0x9B)
#define ID_TEXT_SPAN_REF_DEC_VAL_1000   (GUI_ID_USER + 0x9C)
#define ID_TEXT_SPAN_REF_HEX_1000       (GUI_ID_USER + 0x9D)
#define ID_TEXT_SPAN_REF_HEX_VAL_1000   (GUI_ID_USER + 0x9E)
#define ID_TEXT_ZERO_CAL_TITLE_1000     (GUI_ID_USER + 0x9F)
#define ID_TEXT_SPAN_CAL_TITLE_1000     (GUI_ID_USER + 0xA0)
#define ID_BTN_I_1000                   (GUI_ID_USER + 0xA1)
#define ID_BTN_D_1000                   (GUI_ID_USER + 0xA2)
#define ID_TEXT_1000PPM_CAL_MANUALLY    (GUI_ID_USER + 0xA3)
#define ID_EDIT_1000PPM_CAL_MANUALLY    (GUI_ID_USER + 0xA4)
#define ID_BTN_1000_MANUALLY		        (GUI_ID_USER + 0xA5)
#define ID_TEXT_50PPM_TITLE             (GUI_ID_USER + 0xA6)
#define ID_BTN_50PPM_BACK      	        (GUI_ID_USER + 0xA7)
#define ID_TEXT_1000PPM_TITLE           (GUI_ID_USER + 0xA8)
#define ID_BTN_1000PPM_BACK      	      (GUI_ID_USER + 0xA9)
#define ID_TEXT_FLOW_RATE_1000          (GUI_ID_USER + 0xAA)
#define ID_TEXT_FLOW_RATE_VAL_1000      (GUI_ID_USER + 0xAB)
#define ID_TEXT_PIPE_PRESSURE_1000      (GUI_ID_USER + 0xF1)
#define ID_TEXT_PIPE_PRESSURE_VAL_1000  (GUI_ID_USER + 0xF2)
#define ID_TEXT_ATM_1000                (GUI_ID_USER + 0xF3)
#define ID_TEXT_ATM_VAL_1000            (GUI_ID_USER + 0xF4)
#define ID_TEXT_TEMPERATURE_1000PPM     (GUI_ID_USER + 0x83)
#define ID_TEXT_TEMPERATURE_1000PPM_VAL (GUI_ID_USER + 0x84)

/*1000PPM校准页面资源*/
static const GUI_WIDGET_CREATE_INFO _aDialog7Create[] =
{
	{ FRAMEWIN_CreateIndirect, 0,ID_1000CAL_WIN,                   0,0,480,480 },
  //{ TEXT_CreateIndirect,0, ID_TEXT_1000PPM_TITLE,           5,1,100,30, 0,0x0,0 },
	//{ BUTTON_CreateIndirect, 0, ID_BTN_1000PPM_BACK,        440,0, 40, 40, 0, 0x0, 0 }, 

	{ TEXT_CreateIndirect,0, ID_TEXT_ZERO_CAL_TITLE_1000,    10,   5,  100,30, 0,0x0,0 },

	{ TEXT_CreateIndirect,0, ID_TEXT_TEMPERATURE_1000PPM,     10,72, 99,30, 0,0x0,0 },
	{ TEXT_CreateIndirect,0, ID_TEXT_TEMPERATURE_1000PPM_VAL,165,72, 80,30, 0,0x0,0 }, 
	{ TEXT_CreateIndirect,0, ID_TEXT_FLOW_RATE_1000,          10,106, 140,30, 0,0x0,0 },
	{ TEXT_CreateIndirect,0, ID_TEXT_FLOW_RATE_VAL_1000,     165,105, 80,30, 0,0x0,0 },
	
	{ TEXT_CreateIndirect,0, ID_TEXT_PIPE_PRESSURE_1000,      10,138, 140,30, 0,0x0,0 },
	{ TEXT_CreateIndirect,0, ID_TEXT_PIPE_PRESSURE_VAL_1000, 165,138, 80,30, 0,0x0,0 },
	
	{ TEXT_CreateIndirect,0, ID_TEXT_ATM_1000,                10,171, 140,30, 0,0x0,0 },
	{ TEXT_CreateIndirect,0, ID_TEXT_ATM_VAL_1000,           165,171, 80,30, 0,0x0,0 },
	
	{ TEXT_CreateIndirect,0, ID_TEXT_GAS_CON_1000,            10, 40, 80,30, 0,0x0,0 },
  { TEXT_CreateIndirect,0, ID_TEXT_GAS_CON_VAL_1000,       165, 40, 150,30, 0,0x0,0 },

	{ TEXT_CreateIndirect,0, ID_TEXT_ZERO_STRENGTH_1000,     250, 40, 150,30, 0,0x0,0 },
	{ TEXT_CreateIndirect,0, ID_TEXT_ZERO_STRENGTH_VAL_1000, 410, 40, 100,30, 0,0x0,0 },
  
	{ BUTTON_CreateIndirect, 0, ID_BTN_I_1000,               400,175, 60, 40, 0, 0x0, 0 },
  { BUTTON_CreateIndirect, 0, ID_BTN_RESET_ZERO_1000,      320,175, 40, 40, 0, 0x0, 0 }, 

	{ TEXT_CreateIndirect,0, ID_TEXT_SPAN_CAL_TITLE_1000,     10,240, 130, 30, 0, 0x0,0 },
	{ TEXT_CreateIndirect,0, ID_TEXT_GAS_CON_SPAN_1000,       10,285, 100, 30, 0, 0x0,0 },
  { TEXT_CreateIndirect,0, ID_TEXT_GAS_CON_SPAN_VAL_1000,  100,285, 100, 30, 0, 0x0,0 },

	{ TEXT_CreateIndirect,0, ID_TEXT_CAL_GAS_1000,            10,325, 100,30, 0, 0x0,0 },
	{ EDIT_CreateIndirect,0, ID_EDIT_CAL_GAS_1000,           100,322, 70, 30, 0, 0x0, 0 },

	{ TEXT_CreateIndirect,0, ID_TEXT_SPAN_REF_DEC_1000,      240,285, 150, 30, 0,0x0,0 },
	{ TEXT_CreateIndirect,0, ID_TEXT_SPAN_REF_DEC_VAL_1000,  400,285, 100, 30, 0,0x0,0 },

	{ TEXT_CreateIndirect,0, ID_TEXT_SPAN_REF_HEX_1000,      240,325, 150, 30, 0,0x0,0 },
	{ TEXT_CreateIndirect,0, ID_TEXT_SPAN_REF_HEX_VAL_1000,  400,325, 100,  40, 0,0x0,0 },

	{ BUTTON_CreateIndirect, 0, ID_BTN_D_1000,               400,385, 60, 40, 0, 0x0, 0 },
	{ BUTTON_CreateIndirect, 0, ID_BTN_RESET_SPAN_1000,      320,385, 40, 40, 0, 0x0, 0 },

	{ TEXT_CreateIndirect,0, ID_TEXT_1000PPM_CAL_MANUALLY,    10,392, 100,30, 0, 0x0,0 },
	{ EDIT_CreateIndirect,0, ID_EDIT_1000PPM_CAL_MANUALLY,   100,390, 70, 30, 0, 0x0, 0 },
	{ BUTTON_CreateIndirect, 0, ID_BTN_1000_MANUALLY,        230,385,60, 40, 0, 0x0, 0 },
};





/*********************************************************************
*
*       _cbButton
*
*  Function description:
*     Callback routine for the button created by the user.
*/
static void _cbButton_1000ppm(WM_MESSAGE * pMsg) 
{
  switch (pMsg->MsgId)
	{
			case WM_PAINT:
				BUTTON_Callback(pMsg);
			  if(BUTTON_IsPressed(pMsg->hWin))
				{
					     hide_1000ppm_cal_page = RT_TRUE; 
						   //GUI_EndDialog(WM_GetParent(pMsg->hWin), 0);
				}
				break;
			default:
				BUTTON_Callback(pMsg);
				break;
  }
}





/*1000ppm校准页面回调函数*/
static void _cb1000ppm(WM_MESSAGE* pMsg)
{
	static uint8_t inlet_check_cnt = 0;
	static GUI_HWIN win_btn;
	static int cnt = 0;
	static msg_mq_data_t  msg;
	int     Id; 
	static _cal_msg* msg_ptr;
	static int16_t span_gas_con = 0;
	int     NCode;
	static uint16_t cal_gas = 0;
	static uint16_t show_msg_box = 0;
	static uint16_t temp = 0;
	static uint8_t value[8];
	static char edit_buff[32];
	static uint8_t buff[32];
	switch (pMsg->MsgId)
	{
			case WM_PAINT:
				GUI_SetColor(GUI_GRAY_D0);
				GUI_FillRoundedRect(5, 40, 463, 215,5);
				GUI_FillRoundedRect(5,275, 463, 425,5);
				break;
			case WM_TIMER:
				cnt++;
			  
				if((get_page_index()==device_page)&&(get_ir_ops()==CAL_PAGE)&&(calibration_page==_1000ppm_cal)&&(cnt>5))
				{
					  //实时更新更新数据到界面
					  TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TEMPERATURE_1000PPM_VAL), Get_sensor_temperature(get_ir2_handler())); 
					  TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_GAS_CON_VAL_1000),Get_gas_con(get_ir2_handler(),1));//1:使用补偿值，0：使用原始值
						if(!rt_strstr(Get_zero_strenght(get_ir2_handler()),"0001"))
							TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ZERO_STRENGTH_VAL_1000), Get_zero_strenght(get_ir2_handler()));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_GAS_CON_SPAN_VAL_1000), Get_gas_con(get_ir2_handler(),1));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_DEC_VAL_1000), Get_span_ref_dec(get_ir2_handler()));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_HEX_VAL_1000), Get_span_ref_hex(get_ir2_handler()));
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FLOW_RATE_VAL_1000),get_flowrate_ch());
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_PIPE_PRESSURE_VAL_1000), get_pipe_pressure_ch()); 
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ATM_VAL_1000), get_cur_atmP_ch()); 
						//传感器在线状态监测
						if(is_1000ppm_sensor_exist()==0)
            {
							  show_msg_box++;
								if(show_msg_box>10)
								{
										show_msg_box =0;
										msg.WIN_ID = WM_HBKWIN;
										GUI_LANG_GetTextBuffered(MUL_SENSOR_NOT_AVA_84, msg.msg, sizeof(msg.msg)); 
										rt_mq_send(get_msg_mq(),&msg,sizeof(msg));
								}
						}
						else
						{
								show_msg_box = 0;
						}
						//零点校准成功后弹出提示对话框，并使能满量程校准
						if(Get_zero_cal_sta(get_ir2_handler()))  
						{
							  Set_zero_cal_sta(get_ir2_handler(),RT_FALSE);	
							  msg.WIN_ID = pMsg->hWin;
						    GUI_LANG_GetTextBuffered(MUL_ZERO_CAL_DONE_81, msg.msg, sizeof(msg.msg)); 
						    rt_mq_send(get_msg_mq(),&msg,sizeof(msg));
						}
						//满量程校准成功后弹出提示对话框
						if(Get_span_cal_sta(get_ir2_handler()))  
						{
							  Set_span_cal_sta(get_ir2_handler(),RT_FALSE);	
							  msg.WIN_ID = pMsg->hWin;
						    GUI_LANG_GetTextBuffered(MUL_SPAN_CAL_DOWN_82, msg.msg, sizeof(msg.msg)); 
						    rt_mq_send(get_msg_mq(),&msg,sizeof(msg));
						}
						rt_memset(edit_buff,0,sizeof(edit_buff));
						EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CAL_GAS_1000),edit_buff,5);
						temp = atoi(edit_buff);
						//检查标气浓度值是否被用户修改
						if(cal_gas != temp)        //检查标气浓度值是否被用户修改
						{
							  if(temp<1500)
								{
										cal_gas = temp;
										set_cal_gas_1000ppm(cal_gas);
										msg_ptr->id = 1000;     //ID标识为1000PPM满量程校准气体 
										msg_ptr->data = temp;
										rt_mb_send(&cal_mb,(rt_uint32_t)msg_ptr);
								}
								else
								{
										msg.WIN_ID = WM_HBKWIN;
										GUI_LANG_GetTextBuffered(MUL_INVALID_INPUT_122, msg.msg, sizeof(msg.msg));
										rt_mq_send(get_msg_mq(), &msg, sizeof(msg));
										sprintf(edit_buff,"%d",cal_gas);
										EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CAL_GAS_1000),edit_buff);
								}
								cal_gas = temp;
						}

						if(get_measuring_sta())
						{
								inlet_check_cnt++;
								if(inlet_check_cnt>5)
								{
										inlet_check_cnt = 0;
										extern float get_float_rate(void); 
										//气体流量检查，进气口堵住弹出提示对话框
										if(get_float_rate()<0.2f )
										{
													msg.WIN_ID = pMsg->hWin;
													GUI_LANG_GetTextBuffered(MUL_CHECK_INLET_137, msg.msg, sizeof(msg.msg)); 
													rt_mq_send(get_msg_mq(),&msg,sizeof(msg)); 
										}
								}
						}
						else
						{
								inlet_check_cnt = 0;
						}
			  }
				//点击关闭按钮时隐藏校准界面
				if(hide_1000ppm_cal_page==RT_TRUE)
				{
					     hide_1000ppm_cal_page = RT_FALSE;
						   set_ir_ops(MAIN_PAGE);
				       set_page_index(device_page);
							 calibration_page=_null_specified;
					     WM_HideWindow(hWin_1000ppm_cal);
							 WM_ShowWindow(hWin_setting);
				}
        if(cnt>5)
				{
					 cnt = 0;
				}
				WM_RestartTimer(pMsg->Data.v,100);
				break;
			case WM_INIT_DIALOG:
		    //WM_MakeModal(pMsg->hWin);//不要开启模态对话框模式，窗口隐藏以后界面触摸不响应
			  FRAMEWIN_SetFont(pMsg->hWin, &GUI_Fontml_yahei_28);
				FRAMEWIN_SetText(pMsg->hWin, "1000ppm");
				FRAMEWIN_SetTitleHeight(pMsg->hWin,40);
			  win_btn = FRAMEWIN_AddButton(pMsg->hWin,FRAMEWIN_BUTTON_RIGHT,0,0X118);
			  BUTTON_SetBitmapEx(win_btn, BUTTON_BI_PRESSED, &bmclose, 0, 0);
			  BUTTON_SetBitmapEx(win_btn, BUTTON_BI_UNPRESSED, &bmclose, 0, 0);
			  WM_SetCallback(win_btn, _cbButton_1000ppm);
			
				TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ZERO_CAL_TITLE_1000), &GUI_Fontml_yahei_28);
			  rt_memset(edit_buff,0,sizeof(edit_buff));
			  GUI_LANG_GetTextBuffered(MUL_ZERO_CAL_TITLE_78, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ZERO_CAL_TITLE_1000), edit_buff);

			  TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TEMPERATURE_1000PPM), &GUI_Fontml_yahei_24);
			  TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TEMPERATURE_1000PPM_VAL), &GUI_Fontml_yahei_28);
				rt_memset(edit_buff,0,sizeof(edit_buff));
			  GUI_LANG_GetTextBuffered(MUL_TEMPERATURE_57, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TEMPERATURE_1000PPM), edit_buff);
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TEMPERATURE_1000PPM_VAL), " "); 
			  
			  TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FLOW_RATE_1000), &GUI_Fontml_yahei_24);  
        TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FLOW_RATE_VAL_1000), &GUI_Fontml_yahei_28); 
			  GUI_LANG_GetTextBuffered(MUL_FLOWRATE_62, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FLOW_RATE_1000), edit_buff);
		    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FLOW_RATE_VAL_1000), " "); 
				
				TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_PIPE_PRESSURE_1000), &GUI_Fontml_yahei_24);  
        TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_PIPE_PRESSURE_VAL_1000), &GUI_Fontml_yahei_28); 
				GUI_LANG_GetTextBuffered(MUL_PRESSURE_125, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_PIPE_PRESSURE_1000), edit_buff);
		    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_PIPE_PRESSURE_VAL_1000), " "); 
				
				TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ATM_1000), &GUI_Fontml_yahei_24);  
        TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ATM_VAL_1000), &GUI_Fontml_yahei_28); 
				GUI_LANG_GetTextBuffered(MUL_ATM_124, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ATM_1000), edit_buff);
		    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ATM_VAL_1000), " "); 
				
			  TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_GAS_CON_1000), &GUI_Fontml_yahei_24);
			  TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_GAS_CON_VAL_1000), &GUI_Fontml_yahei_28);
				rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_GAS_CON_73, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_GAS_CON_1000), edit_buff);
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_GAS_CON_VAL_1000), " ");

			  TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ZERO_STRENGTH_1000), &GUI_Fontml_yahei_24);
			  TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ZERO_STRENGTH_VAL_1000), &GUI_Fontml_yahei_28);
				rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_ZERO_STR_74, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ZERO_STRENGTH_1000), edit_buff);
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ZERO_STRENGTH_VAL_1000),  " ");
        rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_OK_20, edit_buff, sizeof(edit_buff));
				BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BTN_I_1000), edit_buff);

				TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_CAL_TITLE_1000), &GUI_Fontml_yahei_28);
				rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_SPAN_CAL_TITLE_79, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_CAL_TITLE_1000), edit_buff);
				
				TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_GAS_CON_SPAN_1000), &GUI_Fontml_yahei_24);
			  TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_GAS_CON_SPAN_VAL_1000), &GUI_Fontml_yahei_28);
				rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_GAS_CON_73, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_GAS_CON_SPAN_1000), edit_buff);
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_GAS_CON_SPAN_VAL_1000), " ");
       
			  TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_CAL_GAS_1000), &GUI_Fontml_yahei_24);
				rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_CAL_GAS_75, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_CAL_GAS_1000), edit_buff);
				 
        EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CAL_GAS_1000), &GUI_Fontml_yahei_28);
				EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CAL_GAS_1000), GUI_TA_VCENTER | GUI_TA_HCENTER);
				EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CAL_GAS_1000), 500, 1);
				EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CAL_GAS_1000),5);
				cal_gas = get_cal_gas_1000ppm();
				rt_memset(edit_buff,0,sizeof(edit_buff));
				sprintf(edit_buff,"%d",get_cal_gas_1000ppm());
				EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CAL_GAS_1000),edit_buff);
				
				EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_1000PPM_CAL_MANUALLY), GUI_TA_VCENTER | GUI_TA_HCENTER);
				TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_1000PPM_CAL_MANUALLY), &GUI_Fontml_yahei_24);
				//GUI_LANG_GetTextBuffered(MUL_MANUALLY_123, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_1000PPM_CAL_MANUALLY), "< M >");
				
				EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_1000PPM_CAL_MANUALLY), &GUI_Fontml_yahei_28);  
				EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_1000PPM_CAL_MANUALLY), GUI_TA_VCENTER | GUI_TA_HCENTER);
				EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_1000PPM_CAL_MANUALLY),5);
				EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_1000PPM_CAL_MANUALLY), 500, 1);
				
        TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_DEC_1000), &GUI_Fontml_yahei_24); 
				TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_DEC_VAL_1000), &GUI_Fontml_yahei_28); 
				rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_SPAN_REF_DEC_76, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_DEC_1000), edit_buff);
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_DEC_VAL_1000), " ");

        TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_HEX_1000), &GUI_Fontml_yahei_24); 
				TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_HEX_VAL_1000), &GUI_Fontml_yahei_28); 
				rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_SPAN_REF_HEX_77, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_HEX_1000), edit_buff);
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_HEX_VAL_1000), " ");
        rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_OK_20, edit_buff, sizeof(edit_buff));
				BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BTN_D_1000), edit_buff);
				BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BTN_1000_MANUALLY), edit_buff);
				
				BUTTON_SetBitmapEx(WM_GetDialogItem(pMsg->hWin, ID_BTN_RESET_ZERO_1000),BUTTON_BI_UNPRESSED,&bmreset,4,4);
				BUTTON_SetBitmapEx(WM_GetDialogItem(pMsg->hWin, ID_BTN_RESET_SPAN_1000),BUTTON_BI_UNPRESSED,&bmreset,4,4);

			  WM_CreateTimer(WM_GetClientWindow(pMsg->hWin),10,1000, 1);           //创建窗口定时器用于实时更新数据
				break;
			case APP_SETLANG:
				rt_memset(edit_buff,0,sizeof(edit_buff));
			  GUI_LANG_GetTextBuffered(MUL_ATM_124, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ATM_1000), edit_buff);
			  GUI_LANG_GetTextBuffered(MUL_PRESSURE_125, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_PIPE_PRESSURE_1000), edit_buff);
			  GUI_LANG_GetTextBuffered(MUL_ZERO_CAL_TITLE_78, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ZERO_CAL_TITLE_1000), edit_buff);
			  rt_memset(edit_buff,0,sizeof(edit_buff));
			  GUI_LANG_GetTextBuffered(MUL_TEMPERATURE_57, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TEMPERATURE_1000PPM), edit_buff);
			  rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_GAS_CON_73, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_GAS_CON_1000), edit_buff);
			  rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_GAS_CON_73, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_GAS_CON_1000), edit_buff);
        rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_ZERO_STR_74, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ZERO_STRENGTH_1000), edit_buff);
        rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_OK_20, edit_buff, sizeof(edit_buff));
				BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BTN_I_1000), edit_buff);
        rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_SPAN_CAL_TITLE_79, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_CAL_TITLE_1000), edit_buff);
			  rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_GAS_CON_73, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_GAS_CON_SPAN_1000), edit_buff);
				rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_CAL_GAS_75, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_CAL_GAS_1000), edit_buff);
				rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_SPAN_REF_DEC_76, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_DEC_1000), edit_buff);
				rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_SPAN_REF_HEX_77, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_HEX_1000), edit_buff);
        rt_memset(edit_buff,0,sizeof(edit_buff));
				GUI_LANG_GetTextBuffered(MUL_OK_20, edit_buff, sizeof(edit_buff));
				BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BTN_D_1000), edit_buff); 	
        GUI_LANG_GetTextBuffered(MUL_FLOWRATE_62, edit_buff, sizeof(edit_buff));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_FLOW_RATE_1000), edit_buff);		

        TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_1000PPM_CAL_MANUALLY), &GUI_Fontml_yahei_24);
				//GUI_LANG_GetTextBuffered(MUL_MANUALLY_123, edit_buff, sizeof(edit_buff));
				//TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_1000PPM_CAL_MANUALLY), edit_buff);
        break;		
      
			case WM_NOTIFY_PARENT:
				/*   */
				Id = WM_GetId(pMsg->hWinSrc);
				/* */
				NCode = pMsg->Data.v;
				switch (Id)
				{
					  case ID_BTN_RESET_ZERO_1000:  //零点恢复出厂
							switch (NCode)
							{
								case WM_NOTIFICATION_CLICKED:
									Set_zero_cal_sta(get_ir2_handler(),RT_FALSE);
									TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ZERO_STRENGTH_VAL_1000),"  .......");	
									set_user_data(Get_sensor_fac_zero_val(get_ir2_handler()));
									set_range_type(_1000_PPM);
								  set_ir_ops(ZERO_POINT_RESET_TO_FAC);
									break;
							}
							break;
						case ID_BTN_RESET_SPAN_1000: //满量程恢复出厂
							switch (NCode)
							{
								case WM_NOTIFICATION_CLICKED:
									Set_span_cal_sta(get_ir2_handler(),RT_FALSE);
									TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_DEC_VAL_1000),"  .......");
                  TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_HEX_VAL_1000),"  ......."); 
									rt_kprintf("fac span val:%s\n",Get_sensor_fac_span_val(get_ir2_handler()));
									set_user_data(Get_sensor_fac_span_val(get_ir2_handler()));
									set_range_type(_1000_PPM);
								  set_ir_ops(SPAN_POINT_RESET_TO_FAC);  
									break;
							}
							break;	
						case ID_EDIT_CAL_GAS_1000:  //标气浓度值编辑
							switch (NCode)
							{
										case WM_NOTIFICATION_CLICKED:
										EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CAL_GAS_1000), edit_buff, 7);
										set_edit_val_to_numpad(edit_buff);
										show_num_pad(WM_GetClientWindow(pMsg->hWin),WM_GetDialogItem(pMsg->hWin, ID_EDIT_CAL_GAS_1000),70,10);
										break;
							}
							break;
						case ID_BTN_I_1000://零点校准按键响应
							switch (NCode)
							{
										case WM_NOTIFICATION_CLICKED:
										Set_zero_cal_sta(get_ir2_handler(),RT_FALSE);	
										TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_ZERO_STRENGTH_VAL_1000),"  .......");		
										set_ir_ops(IDLE_STA);		 
										set_range_type(_1000_PPM); 
										set_user_data("0001");
										set_ir_ops(ZERO_CAL_CONF);
										break;
							}
							break;
						case ID_BTN_D_1000:  //满量程校准按键响应
							switch (NCode)
							{
										case WM_NOTIFICATION_CLICKED:
										set_ir_ops(IDLE_STA);		
										Set_span_cal_sta(get_ir2_handler(),RT_FALSE);
										TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_DEC_VAL_1000),"  .......");
                    TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_HEX_VAL_1000),"  ......."); 
										EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_CAL_GAS_1000),edit_buff,5);
										span_gas_con = atoi(edit_buff);
										if(span_gas_con<=1000 && span_gas_con>0)
									  {
											 span_gas_con = 1000;
									  }
										rt_kprintf("span_gas_con:%d\n",span_gas_con);
									  rt_kprintf("span_ref_dec(SPAN_old):%d\n",get_span_ref_dec(get_ir2_handler()));
									  rt_kprintf("gas_con_dec(Conc_Old):%d\n",get_gas_con_dec(get_ir2_handler())); 
									  temp =  (span_gas_con * get_span_ref_dec(get_ir2_handler()) / (uint16_t)(get_gas_con_dec(get_ir2_handler())));
									  rt_kprintf("Span New=Conc_Cal(%d)*SPAN_old(%d)/Conc_Old(%d)=%d\n",span_gas_con,get_span_ref_dec(get_ir2_handler()),(uint16_t)(get_gas_con_dec(get_ir2_handler())),temp);
									  rt_memset(buff,0,sizeof(buff));
									  sprintf((char*)buff,"%X",temp);
									  rt_kprintf("Span New(HEX):%s\n",buff);
										set_user_data((char*)buff);
										set_range_type(_1000_PPM);
                    set_ir_ops(SPAN_CAL_CONF);
										break;
							}
							break;
					 case ID_EDIT_1000PPM_CAL_MANUALLY:
							 switch (NCode)
								{
											case WM_NOTIFICATION_CLICKED:
											EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_1000PPM_CAL_MANUALLY), edit_buff, 7);
											set_edit_val_to_numpad(edit_buff);
											show_num_pad(WM_GetClientWindow(pMsg->hWin),WM_GetDialogItem(pMsg->hWin, ID_EDIT_1000PPM_CAL_MANUALLY),70,10);
											break;
								}
								break;
					 case ID_BTN_1000_MANUALLY:  //手动满量程校准按键响应ID_BTN_1000_MANUALLY
									switch (NCode)
									{
									     case WM_NOTIFICATION_CLICKED:
											 Set_span_cal_sta(get_ir2_handler(),RT_FALSE);	 
											 set_ir_ops(IDLE_STA);	  
										   EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_1000PPM_CAL_MANUALLY),edit_buff,7);
						           temp = atoi(edit_buff);
											 if(temp>5000 && temp<15000)
											 {
												   TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_DEC_VAL_1000), "  .......");	
											     TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_SPAN_REF_HEX_VAL_1000), "  .......");	
													 rt_memset(buff,0,sizeof(buff));
													 sprintf((char*)buff,"%X",temp);
													 set_user_data((char*)buff);
													 set_range_type(_1000_PPM); 
													 set_ir_ops(SPAN_CAL_CONF);	
											 }
											 else
											 {
												 msg.WIN_ID = WM_HBKWIN;
												 sprintf(msg.msg,"%s","MIN:5000,MAX:15000");
							           GUI_LANG_GetTextBuffered(MUL_SPAN_CAL_DOWN_82, msg.msg, sizeof(msg.msg)); 
							           rt_mq_send(get_msg_mq(),&msg,sizeof(msg)); 
												 set_ir_ops(CAL_PAGE);	 
											 }
										   break;
									}
									break;
				}
				break;
			default:
				WM_DefaultProc(pMsg);
				break;
			}

}




//创建1000ppm校准设置页面
GUI_HWIN create_1000ppm_cal_page(GUI_HWIN win,void* para)
{
			return GUI_CreateDialogBox(_aDialog7Create, GUI_COUNTOF(_aDialog7Create),_cb1000ppm,WM_HBKWIN, 0, 0);
}
