#include "public.h"
#include "DIALOG.h"
#include "string.h"
#include "NUMPAD.h"
#include "eeprom.h"
#include "parameter.h"
#include <stdlib.h>
#include <stdio.h>


/*************************外部变量及函数引用**************************/
extern  uint8_t get_win_index(void);
extern   setting_page_index get_page_index(void);


/*************************本地变量及函数引用**************************/
 





#define ID_WINDOW_4                0x220
#define ID_TEXT_BL                 0x221
#define ID_SILDER_BL               0x222
#define ID_BL_INDIC                0x223
#define ID_BL_EN_SW                0x224
#define ID_BL_TIME                 0x225
#define ID_BL_TIME_UNIT            0x226
#define ID_PWR_OFF_SW              0x227
#define ID_PWR_OFF_TIME            0x228
#define ID_POWER_OFF_TIME_UNIT		 0x229
/*显示设置界面创建资源*/ 
static const GUI_WIDGET_CREATE_INFO _aDialog_Display_Create[] =
{
	{ WINDOW_CreateIndirect, 0,  ID_WINDOW_4, 118,30, 345, 430 },
	{ TEXT_CreateIndirect,   0,  ID_TEXT_BL,  40, 15, 100, 48, 0, 0x0, 0 },
	{ SLIDER_CreateIndirect, 0,  ID_SILDER_BL,40, 80, 260, 50, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,   0,  ID_BL_INDIC, 310,90, 80,  48, 0, 0x0, 0 },
	
	{ BUTTON_CreateIndirect, 0,  ID_BL_EN_SW, 60, 190, 40, 40, 0, 0x0, 0 },
	{ EDIT_CreateIndirect,   0,  ID_BL_TIME, 150, 193, 64, 35, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,   0,  ID_BL_TIME_UNIT, 220,199, 60, 48, 0, 0x0, 0 },

	{ BUTTON_CreateIndirect, 0,  ID_PWR_OFF_SW,60, 280, 40, 40, 0, 0x0, 0 },
	{ EDIT_CreateIndirect,   0,  ID_PWR_OFF_TIME, 150, 283, 64, 35, 0, 0x0, 0 },
	{ TEXT_CreateIndirect,   0,  ID_POWER_OFF_TIME_UNIT, 220,289, 60, 48, 0, 0x0, 0 },
};


//显示页面设置回调函数
static void _cb_Display(WM_MESSAGE * pMsg)
{
	static uint8_t BL = 0;
	static int     NCode;
	static int     Id;
	static uint8_t temp = 0;
	static uint8_t val = 0;
	static uint8_t power_off_val = 0;
	static uint8_t stanby_time = 0;
	static uint8_t pwr_off_time = 0;
	static char buff[32];
	static char edit_buff[32];
	static char acBuffer[32];
	switch (pMsg->MsgId)
	{
		case WM_PAINT:
      GUI_DrawBitmap(&bmbrightness,2,12); 
			break;
		case WM_TIMER:
			if((get_win_index()==1)&&(get_page_index()==display_page)&&(get_ir_ops()==MAIN_PAGE))
			{
					  //如果背光亮度被改变，将新的亮度值更新到EEPROM
						if(BL!= get_lcd_brightness())
						{
								 BL = get_lcd_brightness();
								 if(eeprom_i2c_write(LCD_BRIGHTNESS_ADDR,&BL,1)==RT_EOK)
								 {
										//rt_kprintf("BL write ok\n");
								 }
						}
						//如果背光待机时间值被改变，将新的亮度值更新到EEPROM
						EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME),edit_buff,3);
						stanby_time = atoi(edit_buff);
						if(val!=stanby_time)
						{
								if(stanby_time<250)
								{
									 //rt_kprintf("standby_time:%d\n",stanby_time);
									 set_standby_time(stanby_time);
									 val = stanby_time;
									 if(eeprom_i2c_write(LCD_STANDBY_TIME,&stanby_time,1)==RT_EOK)
									 {
											//rt_kprintf("lcd standby time write ok\n");
									 }
								}
						}
						
						//如果自动关机时间值被改变，将新的值更新到EEPROM
						EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME),edit_buff,3);
						pwr_off_time = atoi(edit_buff);
						if(power_off_val!=pwr_off_time)
						{
								if(pwr_off_time<250)
								{
									 rt_kprintf("pwr_off_time:%d\n",pwr_off_time);
									 set_power_off_time(pwr_off_time);
									 power_off_val = pwr_off_time;
									 if(eeprom_i2c_write(DEV_POWER_OFF_TIME,&pwr_off_time,1)==RT_EOK)
									 {
											rt_kprintf("auto power off time write ok\n");
									 }
								}
						}
			}
			//定时器重启
			WM_RestartTimer(pMsg->Data.v,500);
		  break;
		case WM_INIT_DIALOG:
			//设置背光标题语言
		  TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_BL), &GUI_Fontml_yahei_26);
			GUI_LANG_GetTextBuffered(MUL_BRIGHTNESS_13, acBuffer, sizeof(acBuffer));
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_BL), acBuffer);

			//设置背光滑块滑块默认背光值
		  BL = get_lcd_brightness();
			SLIDER_SetValue(WM_GetDialogItem(pMsg->hWin, ID_SILDER_BL),BL);
		  SLIDER_SetWidth(WM_GetDialogItem(pMsg->hWin, ID_SILDER_BL),30);
			//设置背光亮度指示
			TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_BL_INDIC), &GUI_Fontml_yahei_24);
		  rt_sprintf(buff,"%d",get_lcd_brightness());
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_BL_INDIC), buff);

			//设置背光输入编辑框属性
			EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), GUI_TA_VCENTER | GUI_TA_HCENTER);
			EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), 3);
			 
			EDIT_SetBkColor(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), EDIT_CI_DISABLED, GUI_GRAY_C8);
			EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), &GUI_Fontml_yahei_22);
			EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), 500, 1);
			val = get_standby_time();
			sprintf(edit_buff,"%d",val);
			EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME),edit_buff);
			//设置背光时间单位
			TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME_UNIT), &GUI_Fontml_yahei_22);
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME_UNIT), "Min");

			//设置按钮为Toggle模式
			BUTTON_SetToggleMode(WM_GetDialogItem(pMsg->hWin, ID_BL_EN_SW), 1);
			//设置背光使能按钮图标
			BUTTON_SetBitmapEx(WM_GetDialogItem(pMsg->hWin, ID_BL_EN_SW), BUTTON_BI_UNPRESSED, &bmhibernate,4,5);
			//设置背光使能按钮状态 
		  if(get_standby_sta()==0x01)
			{
				BUTTON_SetPressed(WM_GetDialogItem(pMsg->hWin, ID_BL_EN_SW),1);
				WM_EnableWindow(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME));
				EDIT_SetBkColor(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), EDIT_CI_DISABLED, GUI_WHITE);
				EDIT_SetFocusable(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), 1);
			}
			else if(get_standby_sta()==0x02)
			{
				BUTTON_SetPressed(WM_GetDialogItem(pMsg->hWin, ID_BL_EN_SW),0);
				WM_DisableWindow(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME));
				EDIT_SetBkColor(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), EDIT_CI_DISABLED, GUI_GRAY_C8);
				EDIT_SetFocusable(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), 0);
			}
			
			//设置自动关机时间输入编辑框属性
			EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), GUI_TA_VCENTER | GUI_TA_HCENTER);
			EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), 3);
			 
			EDIT_SetBkColor(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), EDIT_CI_DISABLED, GUI_GRAY_C8);
			EDIT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), &GUI_Fontml_yahei_22);
			EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), 500, 1);
			power_off_val = get_power_off_time();
			
			sprintf(edit_buff,"%d",power_off_val);
			
			EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME),edit_buff);
			//设置自动关机时间单位
			TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_POWER_OFF_TIME_UNIT), &GUI_Fontml_yahei_22);
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_POWER_OFF_TIME_UNIT), "Min");

			//设置自动关机使能按钮为Toggle模式
			BUTTON_SetToggleMode(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_SW), 1);
			//设置自动关机使能按钮图标
			BUTTON_SetBitmapEx(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_SW), BUTTON_BI_UNPRESSED, &bmpoweroff,4,5);
			//设置自动关机使能按钮状态
			if(get_power_off_sta()==0x01)
			{
				BUTTON_SetPressed(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_SW),1);
				WM_EnableWindow(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME));
				EDIT_SetBkColor(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), EDIT_CI_DISABLED, GUI_WHITE);
				EDIT_SetFocusable(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), 1);
			}
			else if(get_power_off_sta()==0x02)
			{
				BUTTON_SetPressed(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_SW),0);
				WM_DisableWindow(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME));
				EDIT_SetBkColor(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), EDIT_CI_DISABLED, GUI_GRAY_C8);
				EDIT_SetFocusable(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), 0);
			} 
		  WM_CreateTimer(WM_GetClientWindow(pMsg->hWin),12,500,1);
			break;
		case APP_SETLANG:
			GUI_LANG_GetTextBuffered(MUL_BRIGHTNESS_13, acBuffer, sizeof(acBuffer));
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_BL), acBuffer);
			break;
		case WM_NOTIFY_PARENT:
			/*  */
			Id = WM_GetId(pMsg->hWinSrc);
			/* */
			NCode = pMsg->Data.v;
			switch (Id)
			{
				case ID_SILDER_BL:
					switch (NCode)
					{
							case WM_NOTIFICATION_VALUE_CHANGED:
								val = SLIDER_GetValue(WM_GetDialogItem(pMsg->hWin, ID_SILDER_BL));
							  set_lcd_brightness(val);
								memset(buff, 0, 1);
								sprintf(buff, "%d", val);
								TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_BL_INDIC), buff);
								break;
					}
					break;
				case ID_BL_EN_SW:
					switch (NCode)
					{
							case WM_NOTIFICATION_CLICKED:
								//更新LCD待机使能状态
								set_standby_sta(0x01);
								WM_EnableWindow(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME));
								EDIT_SetBkColor(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), EDIT_CI_DISABLED, GUI_WHITE);
								EDIT_SetFocusable(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), 1);
							  temp = get_standby_sta();
							  //将LCD待机使能状态写入EEPROM
							  if(eeprom_i2c_write(LCD_STANDBY_STA,&temp,1)==RT_EOK)
								{
										rt_kprintf("lcd sta write ok\n");
								}
								else
								{
										rt_kprintf("lcd sta write failed\n");
								}
								break;
							case WM_NOTIFICATION_RELEASED:
								//更新LCD待机使能状态
								set_standby_sta(0x02);
								WM_DisableWindow(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME));
								EDIT_SetBkColor(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), EDIT_CI_DISABLED, GUI_GRAY_C8);
								EDIT_SetFocusable(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), 0);
							  temp = get_standby_sta();
							  //将LCD待机使能状态写入EEPROM
							  if(eeprom_i2c_write(LCD_STANDBY_STA,&temp,1)==RT_EOK)
								{
										rt_kprintf("lcd sta write ok\n");
								}
								else
								{
										rt_kprintf("lcd sta write failed\n");
								}
								break;
					}
					break;
				case ID_PWR_OFF_SW:
					switch (NCode)
					{
							case WM_NOTIFICATION_CLICKED:
								//更新关机时间使能状态
								set_power_off_sta(0x01);
								WM_EnableWindow(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME));
								EDIT_SetBkColor(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), EDIT_CI_DISABLED, GUI_WHITE);
								EDIT_SetFocusable(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), 1);
							  temp = get_power_off_sta();
							  //将关机时间使能状态写入EEPROM
							  if(eeprom_i2c_write(DEV_POWER_OFF_STA,&temp,1)==RT_EOK)
								{
										rt_kprintf("power off sta write ok\n");
								}
								else
								{
										rt_kprintf("power off sta write failed\n");
								}
								break;
							case WM_NOTIFICATION_RELEASED:
								//更新关机时间使能状态
								set_power_off_sta(0x02);
								WM_DisableWindow(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME));
								EDIT_SetBkColor(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), EDIT_CI_DISABLED, GUI_GRAY_C8);
								EDIT_SetFocusable(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), 0);
							  temp = get_power_off_sta();
							  //将关机时间使能状态写入EEPROM
							  if(eeprom_i2c_write(DEV_POWER_OFF_STA,&temp,1)==RT_EOK)
								{
										rt_kprintf("power off sta write ok\n");
								}
								else
								{
										rt_kprintf("power off sta write failed\n");
								}
								break;
					}
					break;	
				case ID_BL_TIME:
					switch (NCode)
					{
							case WM_NOTIFICATION_CLICKED:
								EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_BL_TIME), edit_buff, 5);
								set_edit_val_to_numpad(edit_buff);
								show_num_pad(pMsg->hWin,WM_GetDialogItem(pMsg->hWin, ID_BL_TIME),1,50);
								break;
							default:break;
					}
					break;
				case ID_PWR_OFF_TIME:
					switch (NCode)
					{
							case WM_NOTIFICATION_CLICKED:
								EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME), edit_buff, 5);
								set_edit_val_to_numpad(edit_buff);
								show_num_pad(pMsg->hWin,WM_GetDialogItem(pMsg->hWin, ID_PWR_OFF_TIME),1,50);
								break;
							default:break;
					}
					break;	
			}
			break;
		default:
			WM_DefaultProc(pMsg);
			break;
	}
}

//创建显示页面
GUI_HWIN create_display_page(GUI_HWIN win,void* para)
{
			return GUI_CreateDialogBox(_aDialog_Display_Create, GUI_COUNTOF(_aDialog_Display_Create), _cb_Display, win, 0, 0);
}
