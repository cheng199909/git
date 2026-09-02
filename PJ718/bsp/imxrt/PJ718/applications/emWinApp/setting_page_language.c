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

/*************************本地变量及函数引用**************************/


#define ID_TEXT_LANGUAGE           0x110
#define ID_WINDOW_7                0x111
/*语言设置界面创建资源*/
static const GUI_WIDGET_CREATE_INFO _aDialog_language_Create[] =
{
	{ WINDOW_CreateIndirect, 0,  ID_WINDOW_7,118,30,345,430},
	{ TEXT_CreateIndirect,   0,  ID_TEXT_LANGUAGE,40,15,100,48,0,0x0,0},
	{ RADIO_CreateIndirect,  "", GUI_ID_RADIO0, 120,80,100,120,0,0x1e02,0},
};


/*语言设置页面回调函数*/
static void _cb_language(WM_MESSAGE * pMsg)
{
	static int     NCode;
	static int     Id;
	static uint8_t  Language;
	static char acBuffer[32];
	switch (pMsg->MsgId)
	{
		case WM_PAINT:
			GUI_DrawBitmap(&bmlanguage, 2, 10); 
			break;
		case WM_INIT_DIALOG:
			Language = GUI_LANG_GetLang();
			RADIO_SetValue(WM_GetDialogItem(pMsg->hWin, GUI_ID_RADIO0), Language);
			GUI_LANG_GetTextBuffered(MUL_CHINESE_16, acBuffer, sizeof(acBuffer));
			RADIO_SetText(WM_GetDialogItem(pMsg->hWin, GUI_ID_RADIO0), acBuffer, 0);
		  GUI_LANG_GetTextBuffered(MUL_ENGLISH_17, acBuffer, sizeof(acBuffer));
			RADIO_SetText(WM_GetDialogItem(pMsg->hWin, GUI_ID_RADIO0), "English", 1);
		  TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LANGUAGE), &GUI_Fontml_yahei_24);
		  GUI_LANG_GetTextBuffered(MUL_LANGUAGE_2, acBuffer, sizeof(acBuffer));
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LANGUAGE), acBuffer);
		  RADIO_SetSpacing(WM_GetDialogItem(pMsg->hWin, GUI_ID_RADIO0),80);
		  RADIO_SetValue(WM_GetDialogItem(pMsg->hWin, GUI_ID_RADIO0),get_Language());
		  break;
		  case APP_SETLANG:
			GUI_LANG_GetTextBuffered(MUL_CHINESE_16, acBuffer, sizeof(acBuffer));
			RADIO_SetText(WM_GetDialogItem(pMsg->hWin, GUI_ID_RADIO0), acBuffer, 0);
			GUI_LANG_GetTextBuffered(MUL_ENGLISH_17, acBuffer, sizeof(acBuffer));
			RADIO_SetText(WM_GetDialogItem(pMsg->hWin, GUI_ID_RADIO0), "English", 1);
			GUI_LANG_GetTextBuffered(MUL_LANGUAGE_2, acBuffer, sizeof(acBuffer));
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_LANGUAGE), acBuffer);
			break;
		case WM_NOTIFY_PARENT:
			/*  */
			Id = WM_GetId(pMsg->hWinSrc);
			/* */
			NCode = pMsg->Data.v;
			switch (Id)
			{
				case GUI_ID_RADIO0: // Notifications sent by 'Radio'
					switch (NCode) 
					{
						case WM_NOTIFICATION_VALUE_CHANGED:
									Language = RADIO_GetValue(pMsg->hWinSrc);
									set_Language(Language);
									 _SetLanguage(Language);
									if(eeprom_i2c_write(LANGUAGE_ADDR,&Language,1)==RT_EOK)
									{
											rt_kprintf("language setting saved\n");
									}
									else
									{
											rt_kprintf("failed to save language setting\n");
									}
									break;
					}
				break;
			}
		break;default:
			WM_DefaultProc(pMsg);
			break;
	}
}


//创建语言设置页面
GUI_HWIN create_languae_page(GUI_HWIN win,void* para)
{
			return GUI_CreateDialogBox(_aDialog_language_Create, GUI_COUNTOF(_aDialog_language_Create), _cb_language, win, 0, 0);
}
