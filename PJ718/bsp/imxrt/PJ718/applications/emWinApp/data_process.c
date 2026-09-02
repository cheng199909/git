#include "public.h"
#include <stdio.h>
#include <string.h>
#include "auto_scale.h"
#include <stdlib.h>
#include <rthw.h>
#include <rtthread.h>
#include "data_process.h"
#include "ff.h"
#include "history_page.h" 
#include "parameter.h"
extern WM_HWIN win0;
extern WM_HWIN win1;
extern WM_HWIN win2;
 
static record_SF6_t dat_sf6;
 
const char *_Table[][3] = 
{
	{ 	 
			dat_sf6.time, 
		  dat_sf6.result, 
	    dat_sf6.unit
	},
};

/*将提取到的数据保存到结构体变量dat中去*/
void set_record_data(record_SF6_t* data)
{
	  rt_memset(dat_sf6.time,0,sizeof(dat_sf6.time));
	  rt_memset(dat_sf6.result,0,sizeof(dat_sf6.result));
	  rt_memset(dat_sf6.unit,0,sizeof(dat_sf6.unit));
	  if(data)
		{
			  rt_memcpy(dat_sf6.time,data->time,strlen(data->time));
//			  rt_kprintf("%s,",dat_sf6.time);

			  rt_memcpy(dat_sf6.result,data->result ,strlen(data->result));
//			  rt_kprintf("%s,",dat_sf6.result);

				rt_memcpy(dat_sf6.unit,data->unit,strlen(data->unit));
//			  rt_kprintf("%s,",dat_sf6.unit);
//			  rt_kprintf("\nend\n");
		}
}

/*提取数据*/
void extra_data(char* src,record_SF6_t *rec_buf)
{
	uint32_t i = 0,j=0;
	if(src!=NULL && rec_buf!=NULL)
	{
		  for(j=0;*(src+i)!=',';j++)
			{
				rec_buf->time[j] = *(src+i); 
				i++;
			}

			i+=1;
		  for(j=0;*(src+i)!=',';j++)
			{
				rec_buf->result[j] = *(src+i); 
				i++;
			} 	
      
			i+=1;
		  for(j=0;*(src+i)!=',';j++)
			{
				rec_buf->unit[j] = *(src+i); 
				i++;
			}
	}	
} 

 

/*将提取到的数据添加到表格*/
void add_data_table(char* data,LISTVIEW_Handle obj,int graph)
{
	  static record_SF6_t val;
	  rt_memset(val.result,0,sizeof(val.result));
	  rt_memset(val.time,0,sizeof(val.time));
	  rt_memset(val.unit,0,sizeof(val.unit));
	  if(data)
		{
			  
				extra_data(data,&val);
			  if(obj)
				{
					  set_record_data(&val);
						LISTVIEW_AddRow(obj, _Table[0]);
				}
			  else
				{
					  extern GRAPH_DATA_Handle  graph_bhData[1];
						GRAPH_DATA_YT_AddValue(graph_bhData[0], atof(val.result)/0.1f);
				}
		}
}


//为文件添加标题
void add_title(void* file_obj_t,char*path,uint8_t language)
{
		char title_buf[100];
	  rt_memset(title_buf,0,100);  
	  FRESULT error;
    UINT bytesWritten;
    volatile bool failedFlag = false;
	  FIL* file_obj = (FIL*)file_obj_t;
	  if(language==0)
		{
				 rt_kprintf("add title 1\n");
				 f_lseek(file_obj,0);
				 sprintf(title_buf,"%s,%s,%s,,,\r\n","時間","結果","單位");
				 error = f_write(file_obj, title_buf, strlen(title_buf), &bytesWritten);
				 if ((error) || (bytesWritten != strlen(title_buf)))
				 {
							rt_kprintf("Write file failed. \r\n");
							failedFlag = true;
				 }
		}
		else if(language==1)
		{
				rt_kprintf("add title english\n");
				f_lseek(file_obj,0);
				sprintf(title_buf,"%s,%s,%s,,,\r\n","Time","Result","Unit");
				error = f_write(file_obj, title_buf, strlen(title_buf), &bytesWritten);
				if ((error) || (bytesWritten != strlen(title_buf)))
				{
						rt_kprintf("Write file failed. \r\n");
						failedFlag = true;
				}
		}
		else
		{
				 rt_kprintf("add title chinese\n");
				 f_lseek(file_obj,0);
				 sprintf(title_buf,"%s,%s,%s,,,\r\n","時間","結果","單位");
				 error = f_write(file_obj, title_buf, strlen(title_buf), &bytesWritten);
				 if ((error) || (bytesWritten != strlen(title_buf)))
				 {
							rt_kprintf("Write file failed. \r\n");
							failedFlag = true;
				 }
		}
}


//将数据写入指定文件
int Write_Data_to_File(void* file_obj_t,char*path,char*data_to_wrtie)
{
	  FRESULT error;
    UINT bytesWritten;
    volatile bool failedFlag = false;
	  FIL* file_obj = (FIL*)file_obj_t;

	  error = f_open(file_obj, path, ( FA_WRITE | FA_READ |FA_OPEN_APPEND));
    //rt_kprintf("open existing:%d\n",error);
	  //如果文件不存在就新建并添加标题栏
	  if(FR_NO_FILE == error)
		{
				error = f_open(file_obj, path, (FA_WRITE | FA_READ | FA_OPEN_ALWAYS | FA_OPEN_APPEND));
			  if(FR_OK == error)
				{
						add_title(file_obj, path,get_Language());
				}
		}

		//如果文件存在就正常写入
		//以追加方式写入
    f_lseek(file_obj,f_size(file_obj));
		error = f_write(file_obj, data_to_wrtie, strlen(data_to_wrtie), &bytesWritten);
		if ((error) || (bytesWritten != strlen(data_to_wrtie)))
		{
				rt_kprintf("Write file failed. \r\n");
				failedFlag = true;
		}

    if (f_close(file_obj))
    {
        rt_kprintf("\r\nClose file failed.\r\n");
        return -1;
    }
		return 0;
}

//从指定文件中读取数据
int read_data_from_file(void* file_obj_t,char*path,LISTVIEW_Handle listview_obj,int graph)
{
	  FRESULT error;
	  FIL* file_obj = (FIL*)file_obj_t;
	  int tempLocate=0;
	  char data_buffer[100];
		error = f_open(file_obj, path, (FA_WRITE | FA_READ | FA_OPEN_ALWAYS));
    if (error)
    {
        if (error == FR_EXIST)
        {
            rt_kprintf("File exists.\r\n");
        }
        else
        {
            rt_kprintf("Open file failed.\r\n");
            return -1;
        }
    }	 
		f_lseek(file_obj, tempLocate); 
		//按行读出所有数据		
		if(error==FR_OK)
		{
			memset(data_buffer,0,sizeof(data_buffer));
			while(tempLocate<file_obj->obj.objsize)
			{
				f_gets(data_buffer,100,file_obj);
				if(tempLocate!=0)
				{
					  if(listview_obj)
						{
								add_data_table(data_buffer,listview_obj,0); 
						}
						else
						{
								add_data_table(data_buffer,RT_NULL,1); 
						}
				}
				tempLocate=f_tell(file_obj);
				//rt_kprintf("tempLocate:%d\n",tempLocate); 
				f_lseek(file_obj, tempLocate);  
				memset(data_buffer,0,100);
			}
		}
	  if (f_close(file_obj))
		{
				rt_kprintf("\r\nClose file failed.\r\n");
				return -1;
		}
		return 0;
}
