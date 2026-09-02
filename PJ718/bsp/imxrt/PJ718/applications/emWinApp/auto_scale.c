#include "public.h"
#include "DIALOG.h"
#include <stdio.h>
#include <string.h>
#include "auto_scale.h"

extern WM_HWIN win0;
extern WM_HWIN win1;
extern WM_HWIN win2;
extern WM_HWIN win3;


void get_max_min_delta(volatile SCALE_DATA_T *TEMP)
{
	int i = 0;
	if (TEMP->len > TEMP->update_time)
	{
		for (i = 0;i<TEMP->update_time;i++)
		{
			TEMP->fs_data[i] = TEMP->temp[TEMP->len - i];
		}
		TEMP->MAX = TEMP->fs_data[0];
		TEMP->min = TEMP->fs_data[0];
		for (i = 0; i <TEMP->update_time; i++)
		{
			if (TEMP->fs_data[i] > TEMP->MAX)
			{
				TEMP->MAX = TEMP->fs_data[i];
			}
			if (TEMP->fs_data[i] < TEMP->min)
			{
				TEMP->min = TEMP->fs_data[i];
			}
		}
		TEMP->delta = TEMP->MAX - TEMP->min;
		if(TEMP->delta<0.01f)
		{
				TEMP->delta = 0.1f;
		}			
	}
}

void update_gprah_scroll(GUI_HWIN win,volatile SCALE_DATA_T* TEMP,int id)
{
  if ((id ==GUI_ID_GRAPH2_H2O ) && (TEMP->delta > 500.0f)  )
	{
				GRAPH_SetScrollValue(WM_GetDialogItem(win0, GUI_ID_GRAPH2_H2O), GUI_COORD_Y, TEMP->temp[TEMP->len]/50-30); 
	}
	else if ((id ==GUI_ID_GRAPH2_H2O) && (TEMP->delta < 500.0f) )
	{
				GRAPH_SetScrollValue(WM_GetDialogItem(win0, GUI_ID_GRAPH2_H2O), GUI_COORD_Y, TEMP->temp[TEMP->len]/10-30); 
	}
	else
	{
			if (TEMP->delta >= 10.0f && TEMP->delta < 50.0f)
			{
				if ((TEMP->temp[TEMP->len]) < 0.0f)
				{
					int k = (int)((TEMP->temp[TEMP->len])*-1.0f);
					GRAPH_SetScrollValue(WM_GetDialogItem(win, id), GUI_COORD_Y, 8950- k);
				}
				else
				{
					int k = (int)((TEMP->temp[TEMP->len])*1.0f);
					GRAPH_SetScrollValue(WM_GetDialogItem(win, id), GUI_COORD_Y, 8950 + k);
				}	
			}

			if (TEMP->delta >= 1.0f && TEMP->delta < 10.0f)
			{
				if ((TEMP->temp[TEMP->len]) < 0.0f)
				{
					int k = (int)(TEMP->temp[TEMP->len]*-10.0f); //取当前测量值加DELTA值得一半，避免波形上下抖动
					GRAPH_SetScrollValue(WM_GetDialogItem(win, id), GUI_COORD_Y, 8950 -k);
				}	
				else
				{
					int k = (int)(TEMP->temp[TEMP->len]*10.0f);
					GRAPH_SetScrollValue(WM_GetDialogItem(win, id), GUI_COORD_Y, 8950 + k);
				}
			}
			if (TEMP->delta >= 0.01f && TEMP->delta <= 1.0f)
			{
				if ((TEMP->temp[TEMP->len]) < 0.0f)
				{
					int k = 8950+(int)(TEMP->temp[TEMP->len] * 100.0f)-5;
					GRAPH_SetScrollValue(WM_GetDialogItem(win, id), GUI_COORD_Y, k);
				}
				else
				{
					int k = 8950+(int)(TEMP->temp[TEMP->len] * 100.0f)-5;
					GRAPH_SetScrollValue(WM_GetDialogItem(win, id), GUI_COORD_Y, k);
				}
			}
	}
}


void update_scale(GUI_HWIN win,volatile SCALE_DATA_T* TEMP, GRAPH_DATA_Handle _ahData,GRAPH_SCALE_Handle _hScaleV,int id)
{
	if (TEMP->time_cnt > TEMP->update_time)
	{
		if(TEMP->update_time != 270)
		{
		  get_max_min_delta(TEMP);
			TEMP->time_cnt = 0;
		}
	}
	//波形定位
	update_gprah_scroll(win, TEMP, id); 
  if ((id ==GUI_ID_GRAPH2_H2O ) && (TEMP->delta > 500.0f))
	{
		  int i;
		  if(TEMP->fac != 50.0f)  //1.避免波形左右抖动；2.量程发生变化时将上次量程的数据更新到新量程并显示
			{
					GRAPH_SCALE_SetFactor(_hScaleV, 50.0f);
					TEMP->fac = 50.0f;
					GRAPH_DATA_YT_Clear(_ahData);
					GRAPH_SetGridDistY(WM_GetDialogItem(win, id), 20);
					for (i = 0; i < TEMP->len; i++)
					{
						 GRAPH_DATA_YT_AddValue(_ahData, TEMP->temp[i] / TEMP->fac);
					}
			}
	}
	else if ((id ==GUI_ID_GRAPH2_H2O) && (TEMP->delta < 500.0f) )
	{
		  int i;
		  if(TEMP->fac != 10.0f) //1.避免波形左右抖动；2.量程发生变化时将上次量程的数据更新到新量程并显示
			{
					GRAPH_SCALE_SetFactor(_hScaleV,10.0f);
					TEMP->fac = 10.0f;
					GRAPH_DATA_YT_Clear(_ahData);
					GRAPH_SetGridDistY(WM_GetDialogItem(win, id), 10);
					for (i = 0; i < TEMP->len; i++)
					{
						 GRAPH_DATA_YT_AddValue(_ahData, TEMP->temp[i] / TEMP->fac);
					}
			}
	}
	else
	{
			if (TEMP->delta > 10.0f && TEMP->delta < 50.0f)
			{
				int i;
				if(TEMP->fac != 1.0f)//1.避免波形左右抖动；2.量程发生变化时将上次量程的数据更新到新量程并显示
				{
						GRAPH_SCALE_SetNumDecs(_hScaleV,0);
						GRAPH_SCALE_SetFactor(_hScaleV, 1.0f);
						TEMP->fac = 1.0f;
						GRAPH_SetGridDistY(WM_GetDialogItem(win, id), 15);
						GRAPH_DATA_YT_Clear(_ahData);
						for (i = 0; i < TEMP->len; i++)
						{
							GRAPH_DATA_YT_AddValue(_ahData, TEMP->temp[i] / TEMP->fac);
						}
				}
			}
			if (TEMP->delta > 1.0f && TEMP->delta < 10.0f)
			{
				int i;
				if(TEMP->fac != 0.1f)//1.避免波形左右抖动；2.量程发生变化时将上次量程的数据更新到新量程并显示
				{
						GRAPH_SCALE_SetNumDecs(_hScaleV,0);
						GRAPH_SCALE_SetFactor(_hScaleV,  0.1f);
						TEMP->fac = 0.1f;
					  if(TEMP->update_time != 270)
						{
								TEMP->update_time = 270;
						}
						GRAPH_SetGridDistY(WM_GetDialogItem(win, id), 10);
						GRAPH_DATA_YT_Clear(_ahData);
						for (i = 0; i < TEMP->len; i++)
						{
							GRAPH_DATA_YT_AddValue(_ahData, TEMP->temp[i] / TEMP->fac);
						}
				}
			}
			if (TEMP->delta > 0.01f && TEMP->delta < 0.9f)
			{
				int i;
				if(TEMP->fac!=0.01f)//1.避免波形左右抖动；2.量程发生变化时将上次量程的数据更新到新量程并显示
				{
						
						GRAPH_SCALE_SetNumDecs(_hScaleV,1);
						GRAPH_SCALE_SetFactor(_hScaleV,  0.01f);
					  TEMP->fac = 0.01f;
						GRAPH_SetGridDistY(WM_GetDialogItem(win, id), 5);
						GRAPH_DATA_YT_Clear(_ahData);
						for (i = 0; i < TEMP->len; i++)
						{
							GRAPH_DATA_YT_AddValue(_ahData, TEMP->temp[i] / TEMP->fac);
						}
				}
			}
	}
	if(TEMP->time_cnt >270)
	{
			TEMP->update_time = 15;
			TEMP->time_cnt = 0;
	}
  GRAPH_DATA_YT_AddValue(_ahData, TEMP->temp[TEMP->len] / TEMP->fac);
}
