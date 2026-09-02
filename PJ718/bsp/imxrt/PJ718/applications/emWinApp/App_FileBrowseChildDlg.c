#include "diskio.h"
#include <stdlib.h>
#include "ff.h"
#include "public.h"
#include "DIALOG.h" 
#include "MainTask.h"
#include <stdio.h>
#include <string.h>
#include "data_process.h"
#include "i2c_devices.h"
#include "lcd_emwin_app.h"
/*
*********************************************************************************************************
*				                      宏定义
*********************************************************************************************************
*/
#define ID_WINDOW_2              (GUI_ID_USER + 0xfF)
#define ID_LISTVIEW_0            (GUI_ID_USER + 0xf0)
#define ID_BUTTON_2              (GUI_ID_USER + 0xf1)
#define ID_BUTTON_6              (GUI_ID_USER + 0xf2)
#define ID_BUTTON_10             (GUI_ID_USER + 0xe1)
#define ID_BUTTON_11             (GUI_ID_USER + 0xe2)
#define ID_BUTTON_OK             (GUI_ID_USER + 0xe3)
#define ID_BUTTON_CANCLE         (GUI_ID_USER + 0xe4)
#define ID_TEXT_MSG              (GUI_ID_USER + 0xe5) 


/*
*********************************************************************************************************
*				                      外部引用
*********************************************************************************************************
*/
extern WM_HWIN win0;
extern WM_HWIN win1;
extern WM_HWIN win2;
extern FIL* get_fileobj(void);
extern int8_t get_sd_sta(void);
/**********************************************************************************************************
*				                      本地变量
**********************************************************************************************************/
extern  uint8_t get_win_index(void);
static rt_sem_t  write_data_msg_sem=RT_NULL;
volatile rt_bool_t write_sta = RT_FALSE;
static GUI_COLOR _aColor[] = { GUI_RED, GUI_YELLOW }; 
GRAPH_DATA_Handle  graph_bhData[1];
GRAPH_SCALE_Handle graph_bScaleV;
extern DWORD space_sd[2];
WM_HWIN hWinTextList;                  							 /* 文本列表对话框句柄 */
const char s_TextPathDir[]={""};                     /* 文本在存储器中的存放路径 */
static WM_HWIN hWin_setting_page;
char  file_path[64];
static GUI_HWIN _hHeader;          									 /*LISTVIEW handler*/
static volatile int row_to_be_deleted;
static volatile uint8_t refresh_flag = 0;

void set_write_sta(rt_bool_t val)
{
		write_sta = val;
}


rt_bool_t get_write_sta(void)
{
		return write_sta;
}

rt_sem_t get_write_file_msg_sem(void)
{
    return write_data_msg_sem;
}


/**********************************************************************************************************
*				                    任务对话框初始化选项
**********************************************************************************************************/
/*根目录文件查看资源*/
static const GUI_WIDGET_CREATE_INFO _aDialogCreateText[] = 
{
  { FRAMEWIN_CreateIndirect, 0,  123, 0, 0, 480, 480 },
	{ LISTVIEW_CreateIndirect,     "Listview",      GUI_ID_LISTVIEW0, 5,     5,     460,  330, 0,   0, 0},
	{ BUTTON_CreateIndirect,       "TEXT",          ID_BUTTON_0,      80,    390,   90,   40,  0,   0, 0},
	{ BUTTON_CreateIndirect,       "DELETE",        ID_BUTTON_1,      300,   390,   90,   40,  0,   0, 0},
	//{ BUTTON_CreateIndirect,     "GRAPH",       ID_BUTTON_2,      80,    405,   90,   40,  0,   0, 0},
};



/*CSV文件浏览窗口资源*/
static const GUI_WIDGET_CREATE_INFO _aDialog2Create[] =
{
	{ FRAMEWIN_CreateIndirect, 0, ID_WINDOW_2, 0, 0, 480, 480 },
	{ LISTVIEW_CreateIndirect, "Listview", GUI_ID_LISTVIEW1, 0, 0, 468,430, 0, 0x0, 0 },
};

/*删除提示界面创建资源*/ 
static const GUI_WIDGET_CREATE_INFO _aDialog15Create[] =
{
	{ FRAMEWIN_CreateIndirect, 0, ID_WINDOW_3,110,110, 275, 200 },
	{ TEXT_CreateIndirect,0, ID_TEXT_MSG,25,50,220, 36,0,0x0,0},
	{ BUTTON_CreateIndirect, 0, ID_BUTTON_OK, 10, 130, 60, 35, 0, 0x0, 0 },
	{ BUTTON_CreateIndirect, 0, ID_BUTTON_CANCLE, 195, 130, 60, 35, 0, 0x0, 0 },
};

/*
*********************************************************************************************************
*	函 数 名: scan_file
*	功能说明: 搜索SD卡根目录下的文件并显示到屏幕 
*	形    参: path  根目录路径
*	返 回 值: 无
*********************************************************************************************************
*/
void scan_file(WM_HWIN hItem,const char* path)
{
	    DIR dir;
	    FRESULT res;
		  FILINFO info;
	    char buf[100];
		  unsigned char i = 0;
			/* 搜索文本添加到listview控件上 */
			res = f_opendir(&dir, path);                       /* Open the directory */
			if (res == FR_OK) 
			{
					while(f_readdir(&dir, &info) == FR_OK && info.fname[0] != 0)
					{
							if(info.fsize>5 && (rt_strstr(info.fname,"CSV")))
							{
 
									LISTVIEW_AddRow(hItem, NULL);
									LISTVIEW_SetItemText(hItem, 0, i, (const char *)info.fname);
									 
									if(info.fsize < 1024)
									{
										sprintf((char *)buf, "%luB", info.fsize);
									}
									else if(info.fsize < 1024*1024)
									{
										sprintf((char *)buf, "%.2fKB", (float)info.fsize/1024);
									}
									else
									{
										sprintf((char *)buf, "%.2fMB", (float)info.fsize/1024/1024);
									}
									LISTVIEW_SetItemText(hItem, 1, i++, (const char *)buf);	
							}	
							/* 设置可存储的文件数最大为50个 */
					}
			}
			else
			{
					rt_kprintf("f_opendir failed\r\n");
			}
 
			f_closedir(&dir);
}





/*删除提示页面回调函数*/
static void _cbDialog15(WM_MESSAGE* pMsg)
{
	WM_HWIN hItem;
	int     NCode;
	int     Id;
	char acBuffer[32];
	switch (pMsg->MsgId)
	{
		case WM_INIT_DIALOG:
			hItem = pMsg->hWin;
			FRAMEWIN_SetFont(hItem, &GUI_Fontml_yahei_22);
			FRAMEWIN_SetTitleHeight(hItem, 25);
			FRAMEWIN_SetClientColor(hItem, GUI_GRAY_D0);
		  rt_memset(acBuffer,0,sizeof(acBuffer));
			GUI_LANG_GetTextBuffered(MUL_TIPS_80, acBuffer, sizeof(acBuffer));
			FRAMEWIN_SetText(hItem, acBuffer);
      
		  rt_memset(acBuffer,0,sizeof(acBuffer));
			GUI_LANG_GetTextBuffered(MUL_OK_20, acBuffer, sizeof(acBuffer));
			BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_OK), acBuffer);
			
		  rt_memset(acBuffer,0,sizeof(acBuffer));
			GUI_LANG_GetTextBuffered(MUL_CANCEL_21, acBuffer, sizeof(acBuffer));
			BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_CANCLE), acBuffer);
      
		  rt_memset(acBuffer,0,sizeof(acBuffer));
		  TEXT_SetTextAlign(WM_GetDialogItem(pMsg->hWin, ID_TEXT_MSG),GUI_TA_HCENTER|GUI_TA_VCENTER);
			GUI_LANG_GetTextBuffered(MUL_DEL_FILE_95, acBuffer, sizeof(acBuffer));
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_MSG), acBuffer);
			break;
		case APP_SETLANG:
		  rt_memset(acBuffer,0,sizeof(acBuffer));
			GUI_LANG_GetTextBuffered(MUL_TIPS_80, acBuffer, sizeof(acBuffer));
			FRAMEWIN_SetText(pMsg->hWin, acBuffer);
			rt_memset(acBuffer,0,sizeof(acBuffer));
		  GUI_LANG_GetTextBuffered(MUL_OK_20, acBuffer, sizeof(acBuffer));
			BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_OK), acBuffer);
		  rt_memset(acBuffer,0,sizeof(acBuffer));
		  GUI_LANG_GetTextBuffered(MUL_CANCEL_21, acBuffer, sizeof(acBuffer));
			BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_CANCLE), acBuffer);
		  rt_memset(acBuffer,0,sizeof(acBuffer));
			GUI_LANG_GetTextBuffered(MUL_DEL_FILE_95, acBuffer, sizeof(acBuffer));
			TEXT_SetText(WM_GetDialogItem(pMsg->hWin, ID_TEXT_MSG), acBuffer);
			break;
		case WM_NOTIFY_PARENT:
			/*   */
			Id = WM_GetId(pMsg->hWinSrc);
			/* */
			NCode = pMsg->Data.v;
			switch (Id)
			{
					case ID_BUTTON_OK:
						switch (NCode)
						{
							case WM_NOTIFICATION_CLICKED:
								LISTVIEW_DeleteRow(_hHeader,row_to_be_deleted); 
							  if(f_unlink(file_path)==FR_OK)
								{
										rt_kprintf("%s is deleted!\n",file_path);
								}
								_hHeader = NULL;
								GUI_EndDialog(pMsg->hWin, 0);
								break;
						}
						break;
					case ID_BUTTON_CANCLE:
						switch (NCode)
						{
							case WM_NOTIFICATION_CLICKED:
								_hHeader = NULL;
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






/*********************************************************************
*
*       _cbButton
*
*  Function description:
*     Callback routine for the button created by the user.
*/
static void _cbButton(WM_MESSAGE * pMsg) 
{
  switch (pMsg->MsgId)
	{
			case WM_PAINT:
				BUTTON_Callback(pMsg);
			  if(BUTTON_IsPressed(pMsg->hWin))
				{
						 GUI_EndDialog(WM_GetParent(pMsg->hWin), 0);
				}
				break;
			default:
				BUTTON_Callback(pMsg);
				break;
  }
}

/*
*********************************************************************************************************
*	函 数 名: _cbDialog2
*	功能说明: 浏览指定CSV文件内容
*	形    参: pMsg   消息指针变量
*	返 回 值: 无
*********************************************************************************************************/
static void _cbDialog2(WM_MESSAGE * pMsg)
{
	static GUI_HWIN win_btn;
	SCROLLBAR_Handle scorllbar;
	//GUI_HWIN hWin;
	WM_HWIN hItem;
	int     NCode;
	int     Id;
	char acbuffer[32];
	HEADER_Handle hHeader;
	switch (pMsg->MsgId)
	{
		  case WM_DELETE:
			  
			  break;
			case WM_INIT_DIALOG:
				/*  */
				hItem = pMsg->hWin;
				//设置窗口属性
			  WM_MakeModal(hItem);
				FRAMEWIN_SetFont(hItem, &GUI_Fontml_yahei_22);
				FRAMEWIN_SetTitleHeight(hItem, 40);
				FRAMEWIN_SetClientColor(hItem, GUI_GRAY_D0);
				FRAMEWIN_SetText(hItem, file_path);
			  win_btn = FRAMEWIN_AddButton(pMsg->hWin,FRAMEWIN_BUTTON_RIGHT,0,0x55);
			  BUTTON_SetBitmapEx(win_btn, BUTTON_BI_PRESSED, &bmclose, 0, 0);
			  BUTTON_SetBitmapEx(win_btn, BUTTON_BI_UNPRESSED, &bmclose, 0, 0);
			  WM_SetCallback(win_btn, _cbButton);
				//FRAMEWIN_AddCloseButton(hItem,FRAMEWIN_BUTTON_RIGHT,1);
				//设置LISTVIEW控件属性
				hItem = WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW1);
			  LISTVIEW_SetAutoScrollV(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW1), 1);
				LISTVIEW_SetGridVis(hItem, 1);
				LISTVIEW_SetHeaderHeight(hItem,40);
				hHeader = LISTVIEW_GetHeader(hItem);
				HEADER_SetFont(hHeader, &GUI_Fontml_yahei_22);
				LISTVIEW_SetFont(hItem, &GUI_Fontml_yahei_22);
				GUI_LANG_GetTextBuffered(MUL_TIME_11, acbuffer, sizeof(acbuffer));
				LISTVIEW_AddColumn(hItem, 180, acbuffer, GUI_TA_HCENTER | GUI_TA_VCENTER);
				GUI_LANG_GetTextBuffered(MUL_RESULT_23, acbuffer, sizeof(acbuffer));
				LISTVIEW_AddColumn(hItem,130, acbuffer, GUI_TA_HCENTER | GUI_TA_VCENTER);
				GUI_LANG_GetTextBuffered(MUL_UNIT_52, acbuffer, sizeof(acbuffer));
				LISTVIEW_AddColumn(hItem, 150, acbuffer, GUI_TA_HCENTER | GUI_TA_VCENTER);
        scorllbar = SCROLLBAR_CreateAttached(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW1), SCROLLBAR_CF_VERTICAL);
        SCROLLBAR_SetWidth(scorllbar,25);
				SCROLLBAR_SetThumbSizeMin(30);
				//读取指定CSV文件到LISTVIEW控件 | GUI_TA_HCENTER | GUI_TA_VCENTER
				//rt_kprintf("add data to ID_LISTVIEW_0\r\n");
        read_data_from_file(get_fileobj(),file_path,WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW1),0); 
				break;
			case APP_SETLANG:
				GUI_LANG_GetTextBuffered(MUL_RECORD_7, acbuffer, sizeof(acbuffer));
				FRAMEWIN_SetText(pMsg->hWin, acbuffer);
				hHeader = LISTVIEW_GetHeader(WM_GetDialogItem(pMsg->hWin, ID_LISTVIEW_0));
				GUI_LANG_GetTextBuffered(MUL_TIME_11, acbuffer, sizeof(acbuffer));
				HEADER_SetItemText(hHeader, 0, acbuffer);
				GUI_LANG_GetTextBuffered(MUL_RESULT_23, acbuffer, sizeof(acbuffer));
				HEADER_SetItemText(hHeader, 1, acbuffer);
				GUI_LANG_GetTextBuffered(MUL_UNIT_52, acbuffer, sizeof(acbuffer));
				HEADER_SetItemText(hHeader, 2, acbuffer);
				break;
			case WM_NOTIFY_PARENT:
				/* */
				Id = WM_GetId(pMsg->hWinSrc);
				/* */
				NCode = pMsg->Data.v;
				switch (Id)
				{
						
				}
				break;
			default:
				WM_DefaultProc(pMsg);
				break;
	}
}



#if 0
//历史记录以图形方式显示--窗口资源
static const GUI_WIDGET_CREATE_INFO _aDialog_Graph_Create[] =
{
	{ FRAMEWIN_CreateIndirect,0,  ID_HISTORY_GRPAH_WINDOW,0,0,480,480},
	{ GRAPH_CreateIndirect,   0,  GUI_ID_GRAPH8,0,0,470,435 },
};

/*GRAPH控件border面板属性设置*/
void _UserDraw10(GUI_HWIN hWin, int Stage)
{
	if (Stage == GRAPH_DRAW_LAST)
	{
		GUI_RECT Rect;
		GUI_RECT RectInvalid;
		int FontSizeY;
	 
		GUI_SetFont(&GUI_Fontml_yahei_22);
		FontSizeY = GUI_GetFontSizeY();
		WM_GetInsideRect(&Rect);
		WM_GetInvalidRect(hWin, &RectInvalid);
		Rect.x1 = Rect.x0 + FontSizeY;
		GUI_SetColor(GUI_YELLOW);
		//GUI_DispStringInRectEx("PPM", &Rect, GUI_TA_LEFT, strlen(acBuffer), GUI_ROTATE_CCW);
	}
}


/*********************************************************************************************************
*	函 数 名: _cbDialog_Graph
*	功能说明: 以图形方式测量历史记录
*	形    参: pMsg   消息指针变量
*	返 回 值: 无
*********************************************************************************************************/
static void _cbDialog_Graph(WM_MESSAGE * pMsg)
{
	SCROLLBAR_Handle scorllbar;
	WM_HWIN hItem;
  int     Id;
	int     NCode;
	char acbuffer[32];
	switch (pMsg->MsgId)
	{
			case WM_INIT_DIALOG:
				hItem = pMsg->hWin;
				FRAMEWIN_SetFont(hItem, &GUI_Fontml_yahei_22);
				FRAMEWIN_SetTitleHeight(hItem, 40);
				FRAMEWIN_SetClientColor(hItem, GUI_GRAY_D0);
				FRAMEWIN_SetText(hItem, file_path);
				FRAMEWIN_AddCloseButton(hItem,FRAMEWIN_BUTTON_RIGHT,1);
				GRAPH_SetVSizeX(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), 1);  
				GRAPH_SetVSizeY(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), 10000);
				graph_bhData[0] = GRAPH_DATA_YT_Create(_aColor[0], 1000, 0, 0);
				GRAPH_AttachData(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), graph_bhData[0]);
        
				//设置刻度可见
				GRAPH_SetGridVis(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), 1);
				GRAPH_SetGridFixedX(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), 10);
				GRAPH_SetUserDraw(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), _UserDraw10);
				GRAPH_SetColor(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), GUI_DARKCYAN, GRAPH_CI_BORDER);
				GRAPH_SetBorder(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8),55, 0, 0, 0);
        
				graph_bScaleV = GRAPH_SCALE_Create(55, GUI_TA_RIGHT, GRAPH_SCALE_CF_VERTICAL, 20);
				GRAPH_SCALE_SetNumDecs(graph_bScaleV, 1);
				GRAPH_SCALE_SetFactor(graph_bScaleV, 0.1f);
				GRAPH_SCALE_SetFactor(graph_bhData[0], 0.1f);
				GRAPH_SCALE_SetTextColor(graph_bScaleV, GUI_YELLOW);
				GRAPH_InvertScrollbar(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), GUI_COORD_X);
		    GRAPH_InvertScrollbar(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), GUI_COORD_Y);
				GRAPH_SetScrollValue(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), GUI_COORD_Y, 8580);
				GRAPH_AttachScale(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), graph_bScaleV);
        GRAPH_SCALE_SetFont(graph_bScaleV, &GUI_Fontml_yahei_22);
				GRAPH_SCALE_SetOff(graph_bScaleV, 1000);
				GRAPH_DATA_XY_SetOffY(graph_bhData[0], 1000);/*实时测量值显示偏移*/
				GRAPH_SetGridDistY(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), 10);
				GRAPH_SetGridDistX(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), 5);/*设置栅格间距，每一格表示1*/
			  scorllbar = SCROLLBAR_CreateAttached(WM_GetDialogItem(pMsg->hWin, GUI_ID_GRAPH8), SCROLLBAR_CF_VERTICAL);
        SCROLLBAR_SetWidth(scorllbar,25);
				SCROLLBAR_SetThumbSizeMin(30);
				read_data_from_file(get_fileobj(),file_path,RT_NULL,1); 
				break;

			case WM_NOTIFY_PARENT:
				/**/
				Id = WM_GetId(pMsg->hWinSrc);
				/* */
				NCode = pMsg->Data.v;
				switch (Id)
				{
						 
				}
				break;
	   default:
				WM_DefaultProc(pMsg);
				break;
			}
}
#endif

/*
*********************************************************************************************************
*	函 数 名: _cbCallbackText
*	功能说明: 文本列表对话框回调函数 
*	形    参: pMsg   消息指针变量
*	返 回 值: 无
*********************************************************************************************************
*/
static void _cbCallbackText(WM_MESSAGE * pMsg) 
{
	  if(!write_data_msg_sem)
		{
			  write_data_msg_sem =  rt_sem_create("write_data_msg_sem",1,RT_IPC_FLAG_FIFO);
				if(write_data_msg_sem)
				{
					 rt_kprintf("write_data_msg_sem created\n");
				}
		}
		static msg_mq_data_t  msg;
    static int NCode, Id;
		static char searchbuf[32];
		static char buf[32];
		static WM_HWIN hItem;
	  static int row_num=0;
		static HEADER_Handle hHeader;          										 /*LISTVIEW handler*/
    switch (pMsg->MsgId) 
    {
			  case WM_PAINT:
										
										break;
			  case WM_TIMER:
//										if((get_win_index()==2)&&(get_ir_ops()==MAIN_PAGE))	
//										{
//												rt_memset(buf,0,32);	
//												LISTVIEW_GetItemText(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0),0,row_num,buf,32);	
//												if(((LISTVIEW_GetSel(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0)))!=-1) && (rt_strlen(buf)>3))
//												{
//														WM_EnableWindow(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_0));
//														WM_EnableWindow(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_1));
//												}
//												else
//												{
//														WM_DisableWindow(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_0));
//														WM_DisableWindow(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_1));
//												}
//												WM_InvalidateWindow(pMsg->hWin);
//										}
										
										if(rt_sem_take(get_write_file_msg_sem(),1)==RT_EOK)
										{
												 if((get_write_sta() == RT_TRUE) && (get_ir_ops()==MAIN_PAGE))  //文件记录是否使能
												 {
														//将每次测量结束后的值写入文件
														 rt_memset(file_path,0,sizeof(file_path));
														 rt_memcpy(file_path,get_year_mon_day(),rt_strlen(get_year_mon_day()));
														 strcat(file_path,".CSV");
														 //rt_kprintf("file_path:%s\n",file_path);
														 rt_memset(buf,0,sizeof(buf));
														 if(get_sd_sta())
														 {
																	 extern DWORD get_disk_free_space(DWORD* space_data);
																	 //判断可用存储空间
																	 if(get_disk_free_space(space_sd)>2048)
																	 {
																						extern char* get_mbuff(void);
																						rt_sprintf(buf,"%s,%s,%s,\r\n",get_time_01(),get_mbuff(),Get_sensor_fra_unit(get_ir1_handler()));
																						Write_Data_to_File(get_fileobj(),file_path,buf);
																						LISTVIEW_DeleteAllRows(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0));
																						scan_file(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0),s_TextPathDir);
																	 }
																	 else
																	 {
																				//存储空间不足
																				msg.WIN_ID = WM_HBKWIN;
																				GUI_LANG_GetTextBuffered(MUL_OUT_OF_MEM_111, searchbuf, sizeof(searchbuf));
																				rt_memcpy(msg.msg,searchbuf,rt_strlen(searchbuf)); 
																				rt_mq_send(get_msg_mq(),&msg,sizeof(msg));
																	 }
														 }
														 else
														 {
																//SD卡挂载异常
																msg.WIN_ID = WM_HBKWIN;
																GUI_LANG_GetTextBuffered(MUL_FILE_ERROR_108, searchbuf, sizeof(searchbuf));
																rt_memcpy(msg.msg,searchbuf,rt_strlen(searchbuf)); 
																rt_mq_send(get_msg_mq(),&msg,sizeof(msg));
														 }
												 }
										}
										
										WM_RestartTimer(pMsg->Data.v,1000);
										break;
		     /* 初始化消息 */
        case WM_INIT_DIALOG:
										hItem = pMsg->hWin;
										//设置窗口属性
										FRAMEWIN_SetTitleHeight(pMsg->hWin, 25);
										FRAMEWIN_SetClientColor(pMsg->hWin, GUI_GRAY_D0);
										GUI_LANG_GetTextBuffered(MUL_RECORD_7, searchbuf, sizeof(searchbuf));
										FRAMEWIN_SetText(pMsg->hWin, searchbuf);
										 
										/* 设置LISTVIEW控件 */
										hItem = WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0);
										LISTVIEW_SetHeaderHeight(hItem, 30);
										hHeader = LISTVIEW_GetHeader(hItem);
										HEADER_SetFont(hHeader, &GUI_Fontml_yahei_22);
										LISTVIEW_SetAutoScrollV(hItem, 1);
										LISTVIEW_SetGridVis(hItem, 1);
										SCROLLBAR_SetWidth(SCROLLBAR_CreateAttached(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0), SCROLLBAR_CF_VERTICAL),25);
										LISTVIEW_SetFont(hItem, &GUI_Fontml_yahei_22);
										SCROLLBAR_SetThumbSizeMin(30);
										LISTVIEW_SetRowHeight(hItem, 30);
										GUI_LANG_GetTextBuffered(MUL_ITEM_22, buf, sizeof(buf));
										LISTVIEW_AddColumn(hItem,240, buf, GUI_TA_VCENTER | GUI_TA_HCENTER);
										GUI_LANG_GetTextBuffered(MUL_SIZE_94, buf, sizeof(buf));
										LISTVIEW_AddColumn(hItem,218, buf, GUI_TA_VCENTER | GUI_TA_HCENTER);
				 
										/* 设置button控件 */
										BUTTON_SetFont(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_0), &GUI_Fontml_yahei_22);
										GUI_LANG_GetTextBuffered(MUL_TEXT_109, buf, sizeof(buf));
										BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_0), buf); 
										
										BUTTON_SetFont(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_2), &GUI_Fontml_yahei_22);
										GUI_LANG_GetTextBuffered(MUL_GRAPH_110, buf, sizeof(buf));
										BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_2), buf); 
										
										BUTTON_SetFont(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_1), &GUI_Fontml_yahei_22);
										GUI_LANG_GetTextBuffered(MUL_DEL_96, buf, sizeof(buf));
										BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_1), buf);
										//遍历根目录文件到表格
										//rt_kprintf("ADD DATA TO GUI_ID_LISTVIEW0\r\n");
										scan_file(hItem,s_TextPathDir);
										WM_CreateTimer(WM_GetClientWindow(pMsg->hWin),3,100, 1);
										break;
		    case APP_SETLANG:
										GUI_LANG_GetTextBuffered(MUL_RECORD_7, buf, sizeof(buf));
										FRAMEWIN_SetText(pMsg->hWin, buf);
										hHeader = LISTVIEW_GetHeader(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0));
										GUI_LANG_GetTextBuffered(MUL_ITEM_22, buf, sizeof(buf));
										HEADER_SetItemText(hHeader,0, buf);
										GUI_LANG_GetTextBuffered(MUL_SIZE_94, buf, sizeof(buf));
										HEADER_SetItemText(hHeader,1, buf);
									 
										BUTTON_SetFont(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_0), &GUI_Fontml_yahei_22);
										GUI_LANG_GetTextBuffered(MUL_TEXT_109, buf, sizeof(buf));
										BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_0), buf); 
										BUTTON_SetFont(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_1), &GUI_Fontml_yahei_22);
										GUI_LANG_GetTextBuffered(MUL_DEL_96, buf, sizeof(buf));
										BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_1), buf);
										BUTTON_SetFont(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_2), &GUI_Fontml_yahei_22);
										GUI_LANG_GetTextBuffered(MUL_GRAPH_110, buf, sizeof(buf));
										BUTTON_SetText(WM_GetDialogItem(pMsg->hWin, ID_BUTTON_2), buf); 
										break;
		    /* 通知消息 */
        case WM_NOTIFY_PARENT:
										Id = WM_GetId(pMsg->hWinSrc); 
										NCode = pMsg->Data.v;        
										switch (Id) 
										{
											/* 点击确定按钮，浏览相应选择的文本 */
											case ID_BUTTON_0:
												switch(NCode) 
												{
													case WM_NOTIFICATION_CLICKED:
														row_num=LISTVIEW_GetSel(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0));	 
														LISTVIEW_GetItemText(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0),0,row_num,buf,32);
														rt_memset(file_path,0,sizeof(file_path));
														rt_memcpy(file_path,buf,rt_strlen(buf));
														if(rt_strstr(file_path,"CSV"))
														{
																GUI_CreateDialogBox(_aDialog2Create, GUI_COUNTOF(_aDialog2Create), _cbDialog2, hWin_setting_page, 0, 0);
														}
														break;
												}
												break;
											/* 点击删除按钮，删除对应的文件 */					
											case ID_BUTTON_1:
												switch(NCode) 
												{
														case WM_NOTIFICATION_CLICKED:
															row_num=LISTVIEW_GetSel(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0));	 
															LISTVIEW_GetItemText(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0),0,row_num,buf,32);
															rt_memset(file_path,0,sizeof(file_path));
															rt_memcpy(file_path,buf,rt_strlen(buf));
															row_to_be_deleted = row_num;
															_hHeader = WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0);
														  row_num=LISTVIEW_GetSel(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0));	 
															LISTVIEW_GetItemText(WM_GetDialogItem(pMsg->hWin, GUI_ID_LISTVIEW0),0,row_num,buf,32);
															rt_memset(file_path,0,sizeof(file_path));
															rt_memcpy(file_path,buf,rt_strlen(buf));
															if(rt_strstr(file_path,"CSV"))
															{
															    GUI_CreateDialogBox(_aDialog15Create, GUI_COUNTOF(_aDialog15Create), _cbDialog15, pMsg->hWin, 0, 0); 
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

/*
*********************************************************************************************************
*	函 数 名: App_FileBrowseChild
*	功能说明: 文本对话框的子窗口，用于显示文本列表
*	形    参: 无
*	返 回 值: 无
*********************************************************************************************************
*/
WM_HWIN CreateWin2(void)
{
  hWin_setting_page = GUI_CreateDialogBox(_aDialogCreateText, GUI_COUNTOF(_aDialogCreateText), _cbCallbackText, WM_HBKWIN, 0, 0);
	return hWin_setting_page;
}

 

/***************************** (END OF FILE) *********************************/
