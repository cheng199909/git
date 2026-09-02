#include "button.h"
#include "public.h"
#include "msg_box.h"

static GUI_HWIN _msg_box = RT_NULL;

#define ID_TEXT_MSG_BOX       (GUI_ID_USER + 0xAC)
#define ID_WINDOW_4           (GUI_ID_USER + 0x31)
#define ID_BUTTON_MSG         (GUI_ID_USER + 0x42)

static char msg_buff[128];

static const GUI_WIDGET_CREATE_INFO _aDialogMsgCreate[] =
{
	{ FRAMEWIN_CreateIndirect, 0, ID_WINDOW_4,70,80, 250, 170 },
	{ TEXT_CreateIndirect,0, ID_TEXT_MSG_BOX,15, 5,220,80,0,0x0,0},
	{ BUTTON_CreateIndirect, 0, ID_BUTTON_MSG,90,95,60,35,0,0x0,0},
};

static void _cb_msg(WM_MESSAGE* pMsg)
{
	int     Id;
	int     NCode;
	char buffer[64];
	switch (pMsg->MsgId)
	{
		 case WM_PAINT:
			GUI_SetBkColor(GUI_WHITE);
			GUI_Clear();
		  break;  
	   case WM_INIT_DIALOG:
			 //WM_MakeModal(pMsg->hWin);
		   FRAMEWIN_SetTitleHeight(pMsg->hWin,20);
		   FRAMEWIN_SetFont(pMsg->hWin, &GUI_Fontml_yahei_24);
		   GUI_LANG_GetTextBuffered(MUL_TIPS_80, buffer, sizeof(buffer));
		   FRAMEWIN_SetText(pMsg->hWin, buffer);
		   TEXT_SetFont(WM_GetDialogItem(pMsg->hWin, ID_TEXT_MSG_BOX), &GUI_Fontml_yahei_24);
		   TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_MSG_BOX),GUI_TA_VCENTER | GUI_TA_HCENTER);
		   TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_MSG_BOX), msg_buff);
		   GUI_LANG_GetTextBuffered(MUL_OK_20, buffer, sizeof(buffer));
		   BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_MSG),buffer);
		   WM_SetStayOnTop( pMsg->hWin , 1); 
		   break;
		 case APP_SETLANG:
			 GUI_LANG_GetTextBuffered(MUL_TIPS_80, buffer, sizeof(buffer));
		   FRAMEWIN_SetText(pMsg->hWin, buffer);
		   GUI_LANG_GetTextBuffered(MUL_OK_20, buffer, sizeof(buffer));
		   BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_MSG),buffer); 
	   case WM_NOTIFY_PARENT:
		   /*   */
		   Id = WM_GetId(pMsg->hWinSrc);
		   /* */
		   NCode = pMsg->Data.v;
		   switch (Id)
		   {
			   case ID_BUTTON_MSG:
				   switch (NCode)
				   {
				      case WM_NOTIFICATION_CLICKED:
							_msg_box=RT_NULL;	
						  GUI_EndDialog(pMsg->hWin,0);
						  break;
				   }
			   default:break;
		   }
	   default:
		   WM_DefaultProc(pMsg);
		   break;
	}
}


void MSG_box(GUI_HWIN win,char* msg)
{
	if(_msg_box==RT_NULL)
	{
			memset(msg_buff,0,sizeof(msg_buff));
			memcpy(msg_buff, msg, strlen(msg));
			_msg_box = GUI_CreateDialogBox(_aDialogMsgCreate, GUI_COUNTOF(_aDialogMsgCreate), _cb_msg, WM_HBKWIN, 50,50);
	}
}
