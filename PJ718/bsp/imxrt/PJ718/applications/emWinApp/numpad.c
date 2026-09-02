#include "GUI.h"
#include "BUTTON.h"
#include "DIALOG.h"
#include "numpad.h"
#include "string.h"
#include "stdio.h"
#include <rtdevice.h>

#define ID_KPAD_EDIT       (GUI_ID_USER + 54)
WM_HWIN hNumPad;
static EDIT_Handle eidt_obj;
 
static char edit_val[10] = {0};
 
char* numpad_val(void)
{   
	return edit_val;
}

void set_edit_val_to_numpad(char*buff)
{
	if (buff == NULL) return;
	memset(edit_val,0,10);
	GUI__memcpy(edit_val, buff, (size_t)strlen(buff));
}



static int _aKey[] = { GUI_KEY_BACKSPACE,GUI_KEY_LEFT,GUI_KEY_RIGHT,GUI_KEY_ENTER,GUI_KEY_ESCAPE };
//
// Bitmap data for arrow keys
//
static GUI_CONST_STORAGE GUI_COLOR _aColorsArrow[] = {
	GUI_MAKE_COLOR(0xFFFFFF), GUI_MAKE_COLOR(0x000000)
};

static GUI_CONST_STORAGE GUI_LOGPALETTE _PalArrow = {
	2,	/* number of entries */
	1, 	/* No transparency */
	&_aColorsArrow[0]
};

static GUI_CONST_STORAGE unsigned char _acArrowRight[] = {
	____XX__, ________,
	____XXXX, ________,
	XXXXXXXX, XX______,
	____XXXX, ________,
	____XX__, ________
};

static GUI_CONST_STORAGE unsigned char _acArrowLeft[] = {
	____XX__, ________,
	__XXXX__, ________,
	XXXXXXXX, XX______,
	__XXXX__, ________,
	____XX__, ________
};

static GUI_CONST_STORAGE GUI_BITMAP _bmArrowRight = {
	10,            /* XSize */
	5,             /* YSize */
	2,             /* BytesPerLine */
	1,             /* BitsPerPixel */
	_acArrowRight, /* Pointer to picture data (indices) */
	&_PalArrow     /* Pointer to palette */
};

static GUI_CONST_STORAGE GUI_BITMAP _bmArrowLeft = {
	10,            /* XSize */
	5,             /* YSize */
	2,             /* BytesPerLine */
	1,             /* BitsPerPixel */
	_acArrowLeft,  /* Pointer to picture data (indices) */
	&_PalArrow     /* Pointer to palette */
};
static const GUI_WIDGET_CREATE_INFO _aDialogNumPad[] = {
	//
	//  Function                 Text      Id              Px   Py   Dx   Dy
	//
	{ WINDOW_CreateIndirect,"NUMPAD",    GUI_ID_USER + 16, 60, 5, 230, 320 },
	{ EDIT_CreateIndirect,       0,      GUI_ID_USER + 17, 5,  5,  220,  40 },
	{ BUTTON_CreateIndirect,   "0",      GUI_ID_USER + 0,  5,  50,  70,  40 },
	{ BUTTON_CreateIndirect,   "1",      GUI_ID_USER + 1,  80, 50,  70,  40 },
	{ BUTTON_CreateIndirect,   "2",      GUI_ID_USER + 2,  155,50,  70,  40 },
	{ BUTTON_CreateIndirect,   "3",      GUI_ID_USER + 3,  5,  95, 70,  40 },
	{ BUTTON_CreateIndirect,   "4",      GUI_ID_USER + 4,  80, 95, 70,  40 },
	{ BUTTON_CreateIndirect,   "5",      GUI_ID_USER + 5,  155,95, 70,  40 },
	{ BUTTON_CreateIndirect,   "6",      GUI_ID_USER + 6,  5,  140, 70,  40 },
	{ BUTTON_CreateIndirect,   "7",      GUI_ID_USER + 7,  80, 140, 70,  40 },
	{ BUTTON_CreateIndirect,   "8",      GUI_ID_USER + 8,  155,140, 70,  40 },
	{ BUTTON_CreateIndirect,   "9",      GUI_ID_USER + 9,  5,  185,70,  40 },
	//{ BUTTON_CreateIndirect,   ".",      GUI_ID_USER + 10, 80, 185,70,  40 },
	{ BUTTON_CreateIndirect,   "Del",    GUI_ID_USER + 11, 155,185,70,  40 },
	{ BUTTON_CreateIndirect,   0,        GUI_ID_USER + 12, 5,  230,100, 40 },
	{ BUTTON_CreateIndirect,   0,        GUI_ID_USER + 13, 125,230,100, 40 },
	{ BUTTON_CreateIndirect,   "OK",     GUI_ID_USER + 14, 5,  275,100, 40 },
	{ BUTTON_CreateIndirect,   "ESC",    GUI_ID_USER + 15, 125,275,100, 40 },
};


/*********************************************************************
*
*       _cbDialogNumPad
*
* Function description
*   Callback function of the numpad.
*/
static void _cbDialogNumPad(WM_MESSAGE * pMsg) {
	GUI_RECT r;
	unsigned i;
	int      NCode;
	unsigned Id;
	int      Pressed;
	WM_HWIN  hDlg;
	WM_HWIN  hItem;
	//char edit_buffer[5] = { 0 };
	Pressed = 0;
	hDlg = pMsg->hWin;
	switch (pMsg->MsgId)
	{
	case WM_PAINT:
		WM_GetClientRect(&r);
		GUI_SetColor(GUI_MAKE_COLOR(0xFFFFFF));
		GUI_DrawRect(r.x0, r.y0, r.x1, r.y1);          /* Draw rectangle around it */
													   /* Draw the bright sides */
		GUI_SetColor(GUI_MAKE_COLOR(0x000000));
		GUI_DrawHLine(r.y0 + 1, r.x0 + 1, r.x1 - 2);   /* Draw top line */
		GUI_DrawVLine(r.x0 + 1, r.y0 + 1, r.y1 - 2);
		/* Draw the dark sides */
		GUI_SetColor(GUI_MAKE_COLOR(0x555555));
		GUI_DrawHLine(r.y1 - 1, r.x0 + 1, r.x1 - 1);
		GUI_DrawVLine(r.x1 - 1, r.y0 + 1, r.y1 - 2);
		WM_MakeModal(hDlg);                           /*set the numpad as mode dialog*/
		break;
	case WM_INIT_DIALOG:
		  WM_MakeModal(pMsg->hWin);
			EDIT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, GUI_ID_USER + 17), GUI_TA_HCENTER | GUI_TA_VCENTER);
			EDIT_EnableBlink(WM_GetDialogItem(pMsg->hWin, GUI_ID_USER + 17), 500, 1); 
			EDIT_SetMaxLen(WM_GetDialogItem(pMsg->hWin, GUI_ID_USER + 17),5);
		  EDIT_SetText(WM_GetDialogItem(pMsg->hWin, GUI_ID_USER + 17), edit_val);
			for (i = 0; i < GUI_COUNTOF(_aDialogNumPad) - 1; i++)
			{
				hItem = WM_GetDialogItem(hDlg, GUI_ID_USER + i);
				BUTTON_SetFocussable(hItem, 0);                       /* Set all buttons non focussable */
				switch (i)
				{
					case 12:
						BUTTON_SetBitmapEx(hItem, 0, &_bmArrowLeft, 45, 18);  /* Set bitmap for arrow left button (unpressed) */
						BUTTON_SetBitmapEx(hItem, 1, &_bmArrowLeft, 45, 18);  /* Set bitmap for arrow left button (pressed) */
						break;
					case 13:
						BUTTON_SetBitmapEx(hItem, 0, &_bmArrowRight, 45, 18); /* Set bitmap for arrow right button (unpressed) */
						BUTTON_SetBitmapEx(hItem, 1, &_bmArrowRight, 45, 18); /* Set bitmap for arrow right button (pressed) */
						break;
					default:break;
				}
			}
			break;
	case WM_NOTIFY_PARENT:
						Id = WM_GetId(pMsg->hWinSrc);         /* Id of widget */
						NCode = pMsg->Data.v;                 /* Notification code */
	          if (Id == (GUI_ID_USER + 17)) return;
						switch (NCode)
						{
							case WM_NOTIFICATION_CLICKED:
								Pressed = 1;
								//lint -fallthrough // No break here.
								// Avoid GCC warning '-Wimplicit-fallthrough':
								// fall through
								
							case WM_NOTIFICATION_RELEASED:
								if ((Id >= GUI_ID_USER) && (Id <= (GUI_ID_USER + GUI_COUNTOF(_aDialogNumPad) - 1)))
								{
									int Key;
									if (Id < GUI_ID_USER + 11)
									{
										char acBuffer[10];
										BUTTON_GetText(pMsg->hWinSrc, acBuffer, sizeof(acBuffer)); /* Get the text of the button */
										if (strstr(acBuffer,"."))   //输入小数时只能输入一个小数点，输入一个小数点以后，禁用小数点输入
										{
											WM_DisableWindow(WM_GetDialogItem(pMsg->hWin, GUI_ID_USER + 10));
										}
										Key = acBuffer[0];
									}
									else
									{
										Key = _aKey[Id - GUI_ID_USER - 11];                        /* Get the text from the array */
									}
									GUI_SendKeyMsg(Key, Pressed);  /* Send a key message to the focussed window */
									if (Key == GUI_KEY_ENTER)
									{
										EDIT_GetText(WM_GetDialogItem(pMsg->hWin, GUI_ID_USER + 17), edit_val,7);
										EDIT_SetText(eidt_obj, edit_val);
										eidt_obj = -1;
										GUI_EndDialog(pMsg->hWin, 0);
									}
									else if (Key == GUI_KEY_ESCAPE)
									{
										GUI_EndDialog(pMsg->hWin, 0);
									}				                              
								}
								break;
							default:break;
						}
						break;
	default:
		WM_DefaultProc(pMsg);
	}
}

/*
show num pad
*/
void show_num_pad(GUI_HWIN para,EDIT_Handle edit_id,int x0,int y0)
{
	eidt_obj = edit_id;
	GUI_CreateDialogBox(_aDialogNumPad, GUI_COUNTOF(_aDialogNumPad), _cbDialogNumPad, para,x0, y0);
}
