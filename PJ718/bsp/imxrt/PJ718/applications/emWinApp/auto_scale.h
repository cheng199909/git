#ifndef _AUTO_SCALE_H
#define _AUTO_SCALE_H
#include "DIALOG.h"
#include "GUI.h"
#include "public.h"
void get_max_min_delta(volatile SCALE_DATA_T *TEMP);
void update_gprah_scroll(GUI_HWIN win, volatile SCALE_DATA_T* TEMP, int id);
void update_scale(GUI_HWIN win,volatile SCALE_DATA_T* TEMP, GRAPH_DATA_Handle _ahData, GRAPH_SCALE_Handle _hScaleV, int id);
#endif
