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
#include "drv_rtc_rx8010.h" 


/*************************外部变量及函数引用**************************/
extern   uint8_t get_win_index(void);
extern   uint8_t cal_page;
extern   void create_login_page(GUI_HWIN win,void* para);
extern   setting_page_index get_page_index(void);


/*************************本地变量及函数引用**************************/
static uint8_t Year = 0, Month = 0, Day = 0,Week = 0;
static uint8_t Hour = 0, Minute = 0, Sec =0;
static set_time_t set_time_val;


static void set_cur_time(set_time_t* val)
{
		set_time_val = *val;
}

set_time_t* get_set_time(void)
{
		return &set_time_val;
}

uint8_t Get_Year(void)
{
	return Year;
}

uint8_t Get_Month(void)
{
	return Month;
}

uint8_t Get_Day(void)
{
	return Day;
}

uint8_t Get_Week(void)
{
	return Week;
}


uint8_t Get_Hour(void)
{
	return Hour;
}

uint8_t Get_Min(void)
{
	return Minute;
}

uint8_t Get_Sec(void)
{
	return Sec;
}


void Set_Year(int y)
{
	Year = y;
	rt_kprintf("year:%d\n",Year);
}

void Set_Month(int m)
{
	Month = m;
	rt_kprintf("Month:%d\n",Month);
}

void Set_Day(int d)
{
	Day = d;
	rt_kprintf("Day:%d\n",Day);
}

void Set_Week(int d)
{
	Week = d;
	rt_kprintf("Week:%d\n",Week);
}

void Set_Hour(int h)
{
	Hour = h;
	rt_kprintf("Hour:%d\n",Hour);
}


void Set_Min(int min)
{
	Minute = min;
	rt_kprintf("Minute:%d\n",Minute);
}

void Set_Sec(int sec)
{
	Sec = sec;
	rt_kprintf("Sec:%d\n",Sec);
}


#define ID_WINDOW_9                (GUI_ID_USER + 0x60)
#define ID_TEXT_TIME11             (GUI_ID_USER + 0x61)
#define ID_TEXT_TIME_SHOW          (GUI_ID_USER + 0x62)
/*日期设置界面创建资源*/
static const GUI_WIDGET_CREATE_INFO _aDialog_date_Create[] =
{
	{ WINDOW_CreateIndirect,   0,  ID_WINDOW_9,118,30,  345, 430 },
	{ TEXT_CreateIndirect,     0,  ID_TEXT_TIME11, 40, 15, 80, 48, 0, 0x0, 0 }, 
	{ TEXT_CreateIndirect,     0,  ID_TEXT_TIME_SHOW,80, 120, 300,100, 0, 0x0, 0 },
};


#define ID_WINDOW_5                (GUI_ID_USER + 0x192)
#define ID_TEXT_DATE               (GUI_ID_USER + 0x193)
#define ID_EDIT_YEAR               (GUI_ID_USER + 0x194)
#define ID_EDIT_MONTH              (GUI_ID_USER + 0x195)
#define ID_EDIT_DAY                (GUI_ID_USER + 0x196)
#define ID_EDIT_HOUR               (GUI_ID_USER + 0x197)
#define ID_EDIT_MIN                (GUI_ID_USER + 0x198)
#define ID_BUTTON_OK_2             (GUI_ID_USER + 0x199)
#define ID_BUTTON_CANCLE_2         (GUI_ID_USER + 0x19a)
#define ID_TEXT_TIME               (GUI_ID_USER + 0x19b)

/*时间设置界面创建资源*/
static const GUI_WIDGET_CREATE_INFO _aDialog_date_setting_Create[] =
{
	{ FRAMEWIN_CreateIndirect, 0, ID_WINDOW_5,15,30, 330, 330 },
	{ TEXT_CreateIndirect, 0, ID_TEXT_DATE, 10, 5, 60, 48, 0, 0x0, 0 },
	{ EDIT_CreateIndirect, 0, ID_EDIT_YEAR, 10, 40, 80, 30, 0, 0x0, 0 },
	{ EDIT_CreateIndirect, 0, ID_EDIT_MONTH, 110, 40, 80, 30, 0, 0x0, 0 },
	{ EDIT_CreateIndirect, 0, ID_EDIT_DAY, 210, 40, 80, 30, 0, 0x0, 0 },
	{ TEXT_CreateIndirect, 0, ID_TEXT_TIME, 10, 110, 60, 48, 0, 0x0, 0 },
	{ EDIT_CreateIndirect, 0, ID_EDIT_HOUR, 10, 145, 80, 30, 0, 0x0, 0 },
	{ EDIT_CreateIndirect, 0, ID_EDIT_MIN, 110, 145, 80, 30, 0, 0x0, 0 },
	{ BUTTON_CreateIndirect, 0, ID_BUTTON_OK_2, 100, 230, 80, 50, 0, 0x0, 0 },
	{ BUTTON_CreateIndirect, 0, ID_BUTTON_CANCLE_2, 220, 230, 80, 50, 0, 0x0, 0 },
};


/*日期时间设置回调函数*/
static void _cbDialog_set_date(WM_MESSAGE * pMsg)
{
	static set_time_t val;
	static int     NCode;
	static int     Id;  
	static char acBuffer[32];
	uint16_t val_data;
	switch (pMsg->MsgId)
	{
		case WM_INIT_DIALOG:
			//设置窗口属性
			WM_MakeModal(pMsg->hWin);
			FRAMEWIN_SetTitleHeight(pMsg->hWin, 25);
			FRAMEWIN_SetClientColor(pMsg->hWin, GUI_GRAY_D0);
			FRAMEWIN_SetFont(pMsg->hWin, &GUI_Fontml_yahei_24);
			GUI_LANG_GetTextBuffered(MUL_CHANGEDT_33, acBuffer, sizeof(acBuffer));
			FRAMEWIN_SetText(pMsg->hWin, acBuffer);
			//设置标题语言
			GUI_LANG_GetTextBuffered(MUL_DATE_12, acBuffer, sizeof(acBuffer));
		  TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_DATE), &GUI_Fontml_yahei_28);
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_DATE), acBuffer);
			
		  TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIME), &GUI_Fontml_yahei_28);
		  GUI_LANG_GetTextBuffered(MUL_TIME_11, acBuffer, sizeof(acBuffer));
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIME), acBuffer);
			//设置按钮语言
			GUI_LANG_GetTextBuffered(MUL_OK_20, acBuffer, sizeof(acBuffer));
			BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_OK_2), acBuffer);
			GUI_LANG_GetTextBuffered(MUL_CANCEL_21, acBuffer, sizeof(acBuffer));
			BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_CANCLE_2), acBuffer);

			//设置EDIT控件属性
		  EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_YEAR),&GUI_Fontml_yahei_24); 
			EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_YEAR), GUI_TA_VCENTER | GUI_TA_HCENTER);
			EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_YEAR),5);
			EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_YEAR),500,1);
			EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_YEAR),get_year());
			
			EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MONTH),&GUI_Fontml_yahei_24); 
			EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MONTH), GUI_TA_VCENTER | GUI_TA_HCENTER);
			EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MONTH),2);
			EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MONTH),500,1);
			EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MONTH),get_month());
			
			EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_DAY),&GUI_Fontml_yahei_24); 
			EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_DAY), GUI_TA_VCENTER | GUI_TA_HCENTER);
			EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_DAY),2);
			EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_DAY),500,1);
			EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_DAY),get_day());
			
			EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_HOUR),&GUI_Fontml_yahei_24); 
			EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_HOUR), GUI_TA_VCENTER | GUI_TA_HCENTER);
			EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_HOUR),2);
			EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_HOUR),500,1);
			EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_HOUR),get_hour());
			
			EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MIN),&GUI_Fontml_yahei_24); 
			EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MIN), GUI_TA_VCENTER | GUI_TA_HCENTER);
			EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MIN),2);
			EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MIN),500,1);
			EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MIN),get_min());
			
			break;
		case APP_SETLANG:
			GUI_LANG_GetTextBuffered(MUL_CHANGEDT_33, acBuffer, sizeof(acBuffer));
			FRAMEWIN_SetText(pMsg->hWin, acBuffer);
			GUI_LANG_GetTextBuffered(MUL_DATE_12, acBuffer, sizeof(acBuffer));
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_DATE), acBuffer);
			GUI_LANG_GetTextBuffered(MUL_TIME_11, acBuffer, sizeof(acBuffer));
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIME), acBuffer);
			GUI_LANG_GetTextBuffered(MUL_OK_20, acBuffer, sizeof(acBuffer));
			BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_OK_2), acBuffer);
			GUI_LANG_GetTextBuffered(MUL_CANCEL_21, acBuffer, sizeof(acBuffer));
			BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_CANCLE_2), acBuffer);
			break;
		case WM_NOTIFY_PARENT:
			Id = WM_GetId(pMsg->hWinSrc);
			NCode = pMsg->Data.v;
			switch (Id)
			{
				case ID_BUTTON_OK_2:
							switch (NCode)
							{
								case WM_NOTIFICATION_CLICKED:
									//获取YEAR数据
									EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_YEAR), acBuffer, 5);
									val_data = atoi(acBuffer);
								  val_data = val_data -2000;
								  if((val_data>=22) && (val_data<=99))
									{
									    Set_Year(val_data);
									}
									//获取MONTH数据
									EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MONTH), acBuffer, 5);
									val_data = atoi(acBuffer);
								  if((val_data>=1) && (val_data<=12))
									{
									    Set_Month(val_data);
									}
									//获取day数据
									EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_DAY), acBuffer, 5);
									val_data = atoi(acBuffer);
								  if((val_data>=1) && (val_data<=31))
									{
									    Set_Day(val_data);
									} 
									val_data = atoi("3");//get_week()
								  if((val_data>=0) && (val_data<=6))
									{
									    Set_Week(val_data);
									} 
									//获取小时数据
									EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_HOUR), acBuffer, 5);
									val_data = atoi(acBuffer);
								  if((val_data>=0) && (val_data<=23))
									{
									    Set_Hour(val_data);
									} 
									//获取分钟数据
									EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MIN), acBuffer, 5);
									val_data = atoi(acBuffer);
								  if((val_data>=0) && (val_data<=59))
									{
									    Set_Min(val_data);
									}
									val.data0[0] = RX8010_SEC;   //秒寄存器起始位置
									val.data0[1] = bin2bcd(0);   
									val.data0[2] = bin2bcd(Get_Min()); 
									val.data0[3] = bin2bcd(Get_Hour()); 
									val.data1[0] = RX8010_MDAY;  //日期寄存器起始位置
									val.data1[1] = bin2bcd(Get_Day()); 
									val.data1[2] = bin2bcd(Get_Month());  
									val.data1[3] = bin2bcd(Get_Year()); 
									rt_kprintf("year:%x\n",val.data1[3]);
                  val.time_changed_sta = RT_TRUE;									
									set_cur_time(&val);
									GUI_EndDialog(pMsg->hWin, 0);
									break;
							}
							break;
				case ID_BUTTON_CANCLE_2:
							switch (NCode)
							{
								case WM_NOTIFICATION_CLICKED:
									GUI_EndDialog(pMsg->hWin, 0);
									break;
							}
							break;
				case ID_EDIT_YEAR:
							switch (NCode)
							{
									case WM_NOTIFICATION_CLICKED:
											EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_YEAR), acBuffer, 5);
											set_edit_val_to_numpad(acBuffer);
											show_num_pad(pMsg->hWin,WM_GetDialogItem(pMsg->hWin, ID_EDIT_YEAR),10,2); 
											break;
							}
							break;
				case ID_EDIT_MONTH:
							switch (NCode)
							{
								 case WM_NOTIFICATION_CLICKED:
										EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MONTH), acBuffer, 5);
										set_edit_val_to_numpad(acBuffer);
										show_num_pad(pMsg->hWin,WM_GetDialogItem(pMsg->hWin, ID_EDIT_MONTH),10,2); 	
										break;
									default:break;
							}
							break;
				case ID_EDIT_DAY:
							switch (NCode)
							{
								  case WM_NOTIFICATION_CLICKED:
										EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_DAY), acBuffer, 5);
										set_edit_val_to_numpad(acBuffer);
										show_num_pad(pMsg->hWin,WM_GetDialogItem(pMsg->hWin, ID_EDIT_DAY),10,2); 	 
									break;
							}
							break;
				case ID_EDIT_HOUR:
							switch (NCode)
							{
								  case WM_NOTIFICATION_CLICKED:
										EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_HOUR), acBuffer, 5);
										set_edit_val_to_numpad(acBuffer);
										show_num_pad(pMsg->hWin,WM_GetDialogItem(pMsg->hWin, ID_EDIT_HOUR),10,2); 	 
									break;
							}
							break;
				case ID_EDIT_MIN:
							switch (NCode)
							{
								  case WM_NOTIFICATION_CLICKED:
										EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_EDIT_MIN), acBuffer, 5);
										set_edit_val_to_numpad(acBuffer);
										show_num_pad(pMsg->hWin,WM_GetDialogItem(pMsg->hWin, ID_EDIT_MIN),10,2); 	  
									break;
							}
							break;
				default:break;
			}
			break;
		default:
			WM_DefaultProc(pMsg);
			break;
	}
}



/*日期设置页面回调函数*/
static void _cb_date(WM_MESSAGE*pMsg)
{
	static int     NCode;
	static int     Id;
	static char acBuffer[32];
	switch (pMsg->MsgId)
	{
			case WM_PAINT:
				GUI_DrawBitmap(&bmtime, 2, 12);
				break;
			case WM_TIMER:
				if((get_win_index()==1) && (get_page_index()==date_page))
				{
						TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIME_SHOW), get_time());
				}
				WM_RestartTimer(pMsg->Data.v,500);
				break;
			case WM_INIT_DIALOG:
        TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIME11), &GUI_Fontml_yahei_24);
				GUI_LANG_GetTextBuffered(MUL_TIME_11, acBuffer, sizeof(acBuffer));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIME11), acBuffer);
				TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIME_SHOW),GUI_FONT_32B_1);
			  WM_CreateTimer(WM_GetClientWindow(pMsg->hWin),2,100,1);
				break;
			case APP_SETLANG:
				//GUI_LANG_GetTextBuffered(MUL_CHANGE_25, acBuffer, sizeof(acBuffer));
				//BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_CHANGE_TIME), acBuffer);
				GUI_LANG_GetTextBuffered(MUL_TIME_11, acBuffer, sizeof(acBuffer));
				TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_TIME), acBuffer);
				break;
			case WM_NOTIFY_PARENT:
				Id = WM_GetId(pMsg->hWinSrc);
				NCode = pMsg->Data.v;
				switch (Id)
				{
						case ID_TEXT_TIME_SHOW: // Notifications sent by 'TEXT'
									switch (NCode)
									{
											case WM_NOTIFICATION_RELEASED:
												    GUI_CreateDialogBox(_aDialog_date_setting_Create, GUI_COUNTOF(_aDialog_date_setting_Create), _cbDialog_set_date, pMsg->hWin, 0, 0); 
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


//创建日期设置页面
GUI_HWIN create_date_page(GUI_HWIN win,void* para)
{
			return GUI_CreateDialogBox(_aDialog_date_Create, GUI_COUNTOF(_aDialog_date_Create), _cb_date, win, 0, 0);
}
