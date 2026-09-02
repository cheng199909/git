#include "public.h"
#include "DIALOG.h"
#include "string.h"
#include "NUMPAD.h"
#include "eeprom.h"
#include "parameter.h"
#include <stdlib.h>
#include <stdio.h>


/*************************外部变量及函数引用**************************/
extern   uint8_t get_win_index(void);
extern   volatile GUI_HWIN hWin_50ppm_cal;
extern   volatile GUI_HWIN hWin_1000ppm_cal;
extern   uint8_t calibration_page;
extern void set_pump_sta(int sta);
										    
/*************************本地变量及函数引用**************************/
static GUI_HWIN hwin; 


#define ID_USER_ADMIN              (GUI_ID_USER + 0x56)
#define ID_USER_PASSWORD           (GUI_ID_USER + 0x57)
#define ID_USER_ADMIN_EDIT         (GUI_ID_USER + 0x58)
#define ID_USER_PASSWORD_EDIT      (GUI_ID_USER + 0x59)

/*登录界面创建资源*/ 
static const GUI_WIDGET_CREATE_INFO _aDialog5Create[] =
{
	{ FRAMEWIN_CreateIndirect, 0, ID_WINDOW_3, 30,80, 275, 200 },
	{ TEXT_CreateIndirect,0,      ID_USER_ADMIN,30,30, 60, 36, 0,0x0,0 },
	{ TEXT_CreateIndirect,0,      ID_USER_PASSWORD,30,74, 80, 36, 0,0x0,0 },
	{ EDIT_CreateIndirect,0,      ID_USER_ADMIN_EDIT, 115, 30, 100, 30, 0, 0x0, 0 },
	{ EDIT_CreateIndirect,0,      ID_USER_PASSWORD_EDIT,115, 70, 100, 30, 0, 0x0, 0 },
	{ BUTTON_CreateIndirect, 0,   ID_BUTTON_OK_1, 10, 130, 60, 35, 0, 0x0, 0 },
	{ BUTTON_CreateIndirect, 0,   ID_BUTTON_CANCLE_1, 195, 130, 60, 35, 0, 0x0, 0 },
};


/*登录页面回调函数*/
static void _cbDialog5(WM_MESSAGE* pMsg)
{
	WM_HWIN hItem;
	int  NCode;
	int  Id;
	char acBuffer[32];
	char edit_buff_user[32];
	char edit_buff_psw[32];
	switch (pMsg->MsgId)
	{
		case WM_PAINT:
			GUI_SetBkColor(GUI_WHITE);
			GUI_Clear();
		  break;
		case WM_INIT_DIALOG:
			hItem = pMsg->hWin;
			FRAMEWIN_SetFont(hItem, &GUI_Fontml_yahei_22);
			FRAMEWIN_SetTitleHeight(hItem, 25);
			FRAMEWIN_SetClientColor(hItem, GUI_GRAY_D0);
		  rt_memset(acBuffer,0,sizeof(acBuffer));
			GUI_LANG_GetTextBuffered(MUL_LOGIN_53, acBuffer, sizeof(acBuffer));
			FRAMEWIN_SetText(hItem, acBuffer);
         
      rt_memset(acBuffer,0,sizeof(acBuffer));		
			GUI_LANG_GetTextBuffered(MUL_USER_40, acBuffer, sizeof(acBuffer));
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_USER_ADMIN), acBuffer);
		  
			rt_memset(acBuffer,0,sizeof(acBuffer));
		  GUI_LANG_GetTextBuffered(MUL_PSW_41, acBuffer, sizeof(acBuffer));
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_USER_PASSWORD), acBuffer);
      
		  rt_memset(acBuffer,0,sizeof(acBuffer));
			GUI_LANG_GetTextBuffered(MUL_OK_20, acBuffer, sizeof(acBuffer));
			BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_OK_1), acBuffer);
			
		  rt_memset(acBuffer,0,sizeof(acBuffer));
			GUI_LANG_GetTextBuffered(MUL_CANCEL_21, acBuffer, sizeof(acBuffer));
			BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_CANCLE_1), acBuffer);
			 
			EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_USER_ADMIN_EDIT), GUI_TA_VCENTER | GUI_TA_HCENTER);
			EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_USER_ADMIN_EDIT), "111");
			EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_USER_ADMIN_EDIT), 500, 1);
			EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_USER_ADMIN_EDIT), 6);

			EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_USER_PASSWORD_EDIT), GUI_TA_VCENTER | GUI_TA_HCENTER);
			EDIT_SetText(WM_GetDialogItem(pMsg->hWin, ID_USER_PASSWORD_EDIT), "");
			EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, ID_USER_PASSWORD_EDIT), 500, 1);
			EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, ID_USER_PASSWORD_EDIT), 6);
			break;
		case APP_SETLANG:
		  rt_memset(acBuffer,0,sizeof(acBuffer));
			GUI_LANG_GetTextBuffered(MUL_LOGIN_53, acBuffer, sizeof(acBuffer));
			FRAMEWIN_SetText(pMsg->hWin, acBuffer);
			rt_memset(acBuffer,0,sizeof(acBuffer));
		  GUI_LANG_GetTextBuffered(MUL_OK_20, acBuffer, sizeof(acBuffer));
			BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_OK_1), acBuffer);
		  rt_memset(acBuffer,0,sizeof(acBuffer));
		  GUI_LANG_GetTextBuffered(MUL_CANCEL_21, acBuffer, sizeof(acBuffer));
			BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_CANCLE_1), acBuffer);
			break;
		case WM_NOTIFY_PARENT:
			/*   */
			Id = WM_GetId(pMsg->hWinSrc);
			/* */
			NCode = pMsg->Data.v;
			switch (Id)
			{
					case ID_USER_ADMIN_EDIT:
						switch (NCode)
						{
							case WM_NOTIFICATION_CLICKED:
								EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_USER_ADMIN_EDIT), edit_buff_user, 6);
								set_edit_val_to_numpad(edit_buff_user);
								show_num_pad(hwin,WM_GetDialogItem(pMsg->hWin, ID_USER_ADMIN_EDIT),1,50);
								break;
							default:break;
						}
						break;
					case ID_USER_PASSWORD_EDIT:
						switch (NCode)
						{
							case WM_NOTIFICATION_CLICKED:
								EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_USER_PASSWORD_EDIT), edit_buff_psw, 6);
								set_edit_val_to_numpad(edit_buff_psw);
								show_num_pad(hwin,WM_GetDialogItem(pMsg->hWin, ID_USER_PASSWORD_EDIT),1,50);
								break;
							default:break;
						}
						break;
					case ID_BUTTON_OK_1:
						switch (NCode)
						{
							case WM_NOTIFICATION_CLICKED:
								EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_USER_ADMIN_EDIT), edit_buff_user, 7);
								EDIT_GetText(WM_GetDialogItem(pMsg->hWin, ID_USER_PASSWORD_EDIT), edit_buff_psw, 7);
								if((strcmp("111",edit_buff_user) == 0) && (strcmp("1",edit_buff_psw) == 0))
								{
										GUI_EndDialog(pMsg->hWin, 0);
										if (calibration_page == _50ppm_cal)
										{
											  //设置当前页面为校准页面
											  set_ir_ops(CAL_PAGE);
											  //量程为50ppm
											  set_range_type(_50_PPM);
											  WM_HideWindow(win1);
											  WM_ShowWindow(hWin_50ppm_cal);
										}
										else if (calibration_page == _1000ppm_cal)
										{
											  //设置当前页面为校准页面
											  set_ir_ops(CAL_PAGE);
											  //量程为1000ppm
											  set_range_type(_1000_PPM);
											  WM_HideWindow(win1);
											  WM_ShowWindow(hWin_1000ppm_cal);
										}
								}
								else
								{
									  //登录密码不对就关闭登录窗口
									  calibration_page = _null_specified;
									  GUI_EndDialog(pMsg->hWin, 0);
								}
								break;
						}
						break;
					case ID_BUTTON_CANCLE_1:
						switch (NCode)
						{
							case WM_NOTIFICATION_CLICKED:
								//点击取消按钮时关闭登录窗口
								GUI_EndDialog(pMsg->hWin, 0);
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


//创建登录页面
void create_login_page(GUI_HWIN win,void* para)
{
	   hwin = win;
		 GUI_CreateDialogBox(_aDialog5Create, GUI_COUNTOF(_aDialog5Create), _cbDialog5, win, 0, 0);
}
