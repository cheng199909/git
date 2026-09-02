#include "public.h"
#include <stdio.h>
#include <string.h>
#include "auto_scale.h"
#include <stdlib.h>
#include <rthw.h>
#include <rtthread.h>
#include "data_process.h"
#include "ff.h"
#include "parameter.h"
#include "../ui.h"

static record_SF6_t dat_sf6;
int m = 1;

float  correction_50_ppm_data[8][2] = { //default values
                {0.0f, 0.0f},
                {0.5f, 0.5f},
                {1.0f, 1.0f},
                {5.0f, 5.0f},
                {10.0f, 10.0f},
                {20.0f, 20.0f},
                {50.0f, 50.0f},
                {55.0f, 55.0f},
};


float  ir_coefficient[3];

const char *_Table[][3] =
{
    {
        dat_sf6.time,
        dat_sf6.result,
        dat_sf6.unit
    },
};


void set_record_data(record_SF6_t* data)
{
    rt_memset(dat_sf6.time, 0, sizeof(dat_sf6.time));
    rt_memset(dat_sf6.result, 0, sizeof(dat_sf6.result));
    rt_memset(dat_sf6.unit, 0, sizeof(dat_sf6.unit));
    if (data)
    {
        rt_memcpy(dat_sf6.time, data->time, strlen(data->time));
        rt_memcpy(dat_sf6.result, data->result, strlen(data->result));
        rt_memcpy(dat_sf6.unit, data->unit, strlen(data->unit));
    }
}


void extra_data(char* src, record_SF6_t *rec_buf)
{
    if (src != NULL && rec_buf != NULL)
    {
        sscanf(src, "%[^,],%[^,],%[^,],%[^,],%[^,], %[^,], %[^,]",
               rec_buf->time, rec_buf->project_no, rec_buf->Device_id,
               rec_buf->location, rec_buf->inspector, rec_buf->result, rec_buf->unit);
    }
}


void add_data_table(char* data, lv_obj_t *table, uint16_t index, int graph)
{
    static record_SF6_t val;
    rt_memset(val.result, 0, sizeof(val.result));
    rt_memset(val.project_no, 0, sizeof(val.project_no));
    rt_memset(val.Device_id, 0, sizeof(val.Device_id));
    rt_memset(val.location, 0, sizeof(val.location));
    rt_memset(val.inspector, 0, sizeof(val.inspector));
    rt_memset(val.time, 0, sizeof(val.time));
    rt_memset(val.unit, 0, sizeof(val.unit));
    if (data)
    {
        extra_data(data, &val);
        if (table)
        {
            lv_table_set_cell_value(table, index, 0, val.time);
            lv_table_set_cell_value(table, index, 1, val.project_no);
            lv_table_set_cell_value(table, index, 2, val.Device_id);
            lv_table_set_cell_value(table, index, 3, val.location);
            lv_table_set_cell_value(table, index, 4, val.inspector);
            lv_table_set_cell_value(table, index, 5, val.result);
            lv_table_set_cell_value(table, index, 6, val.unit);
        }
        else
        {
            //graph mode display
        }
    }
}


void add_title(void* file_obj_t, char* path, uint8_t language)
{
    char title_buf[100];
    rt_memset(title_buf, 0, 100);
    FRESULT error;
    UINT bytesWritten;
    FIL* file_obj = (FIL*)file_obj_t;
    if (language == 0)
    {
        rt_kprintf("add title 1\n");
        f_lseek(file_obj, 0);
        snprintf(title_buf, sizeof(title_buf), "%s,%s,%s,,,\r\n", "Time", "Result", "Unit");
        error = f_write(file_obj, title_buf, strlen(title_buf), &bytesWritten);
        if ((error) || (bytesWritten != strlen(title_buf)))
        {
            rt_kprintf("Write file failed. \r\n");
        }
    }
    else if (language == 1)
    {
        rt_kprintf("add title english\n");
        f_lseek(file_obj, 0);
        snprintf(title_buf, sizeof(title_buf), "%s,%s,%s,,,\r\n", "Time", "Result", "Unit");
        error = f_write(file_obj, title_buf, strlen(title_buf), &bytesWritten);
        if ((error) || (bytesWritten != strlen(title_buf)))
        {
            rt_kprintf("Write file failed. \r\n");
        }
    }
    else
    {
        rt_kprintf("add title chinese\n");
        f_lseek(file_obj, 0);
        snprintf(title_buf, sizeof(title_buf), "%s,%s,%s,,,\r\n", "Time", "Result", "Unit");
        error = f_write(file_obj, title_buf, strlen(title_buf), &bytesWritten);
        if ((error) || (bytesWritten != strlen(title_buf)))
        {
            rt_kprintf("Write file failed. \r\n");
        }
    }
}

/* Unified file write helper */
typedef enum {
    FILE_WRITE_APPEND,
    FILE_WRITE_OVERWRITE,
} file_write_mode_t;

static FRESULT file_write(FIL *file_obj, const char *path, const char *data, file_write_mode_t mode)
{
    FRESULT error;
    UINT bytesWritten;

    if (mode == FILE_WRITE_APPEND)
    {
        error = f_open(file_obj, path, FA_WRITE | FA_READ | FA_OPEN_APPEND);
        if (error == FR_NO_FILE)
            error = f_open(file_obj, path, FA_WRITE | FA_READ | FA_CREATE_NEW);
    }
    else
    {
        error = f_open(file_obj, path, FA_WRITE | FA_READ | FA_CREATE_ALWAYS);
    }

    if (error != FR_OK)
    {
        rt_kprintf("open failed: %d\n", error);
        return error;
    }

    f_lseek(file_obj, f_size(file_obj));
    error = f_write(file_obj, data, strlen(data), &bytesWritten);
    if ((error) || (bytesWritten != strlen(data)))
    {
        rt_kprintf("Write file failed.\r\n");
        f_close(file_obj);
        return error ? error : FR_DISK_ERR;
    }

    if (f_close(file_obj))
    {
        rt_kprintf("\r\nClose file failed.\r\n");
        return -1;
    }
    return 0;
}

/* Legacy wrappers */
FRESULT Write_Data_to_File(FIL* file_obj, char* path, char* data_to_wrtie)
{
    return file_write(file_obj, path, data_to_wrtie, FILE_WRITE_APPEND);
}

FRESULT wirte_data_to_file(FIL* file_obj, char* path, char* data_to_wrtie)
{
    return file_write(file_obj, path, data_to_wrtie, FILE_WRITE_OVERWRITE);
}

FRESULT save_location_inspector(FIL* file_obj, char* path, char* data_to_wrtie)
{
    return file_write(file_obj, path, data_to_wrtie, FILE_WRITE_OVERWRITE);
}

/* Streaming log file helpers — keep file open across writes */
static FIL g_log_file;
static int g_log_sync_count;
#define LOG_SYNC_INTERVAL 10

int log_file_open(const char *path)
{
    FRESULT error = f_open(&g_log_file, path, FA_WRITE | FA_READ | FA_OPEN_APPEND);
    if (error == FR_NO_FILE)
        error = f_open(&g_log_file, path, FA_WRITE | FA_READ | FA_CREATE_NEW);
    if (error != FR_OK)
    {
        rt_kprintf("log_file_open failed: %d\n", error);
        return -1;
    }
    f_lseek(&g_log_file, f_size(&g_log_file));
    g_log_sync_count = 0;
    return 0;
}

int log_file_write(const char *data)
{
    UINT bytesWritten;
    FRESULT error = f_write(&g_log_file, data, strlen(data), &bytesWritten);
    if ((error) || (bytesWritten != strlen(data)))
    {
        rt_kprintf("log_file_write failed.\r\n");
        return -1;
    }

    g_log_sync_count++;
    if (g_log_sync_count >= LOG_SYNC_INTERVAL)
    {
        f_sync(&g_log_file);
        g_log_sync_count = 0;
    }
    return 0;
}

void log_file_close(void)
{
    f_close(&g_log_file);
}

/* Read location/inspector info */
int read_location_inspector(FIL* file_obj, const char* path, char* buffer)
{
    FRESULT error;
    int tempLocate = 0;

    error = f_open(file_obj, path, (FA_WRITE | FA_READ | FA_OPEN_ALWAYS));
    if (error)
    {
        if (error == FR_EXIST)
        {
            rt_kprintf("File exists.\r\n");
            return -1;
        }
        else
        {
            rt_kprintf("Open file failed. err_no.:%d\r\n", error);
            return -2;
        }
    }

    f_lseek(file_obj, tempLocate);
    if (error == FR_OK)
    {
        f_gets(buffer, 100, file_obj);
    }
    if (f_close(file_obj))
    {
        rt_kprintf("\r\nClose file failed.\r\n");
        return -3;
    }
    return 0;
}


/* Read IR coefficient data */
int read_ir_coefficient_data(FIL* file_obj, const char* path, char* buffer)
{
    FRESULT error;
    int tempLocate = 0;

    error = f_open(file_obj, path, (FA_WRITE | FA_READ | FA_OPEN_ALWAYS));
    if (error)
    {
        if (error == FR_EXIST)
        {
            rt_kprintf("File exists.\r\n");
            return -1;
        }
        else
        {
            rt_kprintf("Open file failed. err_no.:%d\r\n", error);
            return -2;
        }
    }

    f_lseek(file_obj, tempLocate);
    if (error == FR_OK)
    {
        f_gets(buffer, 100, file_obj);
    }
    if (f_close(file_obj))
    {
        rt_kprintf("\r\nClose file failed.\r\n");
        return -3;
    }
    return 0;
}


/* Read file data into table/graph */
int read_data_from_file(FIL* file_obj, const char* path, lv_obj_t *table, int graph)
{
    FRESULT error;
    uint16_t start_index = 0;
    int tempLocate = 0;
    char data_buffer[120];
    rt_kprintf("file path:%s\n", path);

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
    if (error == FR_OK)
    {
        memset(data_buffer, 0, sizeof(data_buffer));
        while (tempLocate < file_obj->obj.objsize)
        {
            f_gets(data_buffer, 100, file_obj);
            if (tempLocate != 0)
            {
                if (table)
                {
                    add_data_table(data_buffer, table, start_index, 0);
                }
                else
                {
                    //add_data_table(data_buffer, RT_NULL, i, 1);
                }
            }
            start_index++;
            tempLocate = f_tell(file_obj);
            f_lseek(file_obj, tempLocate);
            memset(data_buffer, 0, sizeof(data_buffer));
        }
    }
    if (f_close(file_obj))
    {
        rt_kprintf("\r\nClose file failed.\r\n");
        return -1;
    }
    return 0;
}


void scan_file(lv_obj_t *table, const char* path)
{
    uint16_t i = 1;
    DIR dir;
    FRESULT res;
    FILINFO info;
    char buf[100];

    res = f_opendir(&dir, path);
    if (res == FR_OK)
    {
        while (f_readdir(&dir, &info) == FR_OK && info.fname[0] != 0)
        {
            if (info.fsize > 5 && (rt_strstr(info.fname, "CSV")))
            {
                lv_table_set_cell_value(table, i, 0, (const char *)info.fname);

                if (info.fsize < 1024)
                {
                    snprintf((char *)buf, sizeof(buf), "%luB", info.fsize);
                }
                else if (info.fsize < 1024 * 1024)
                {
                    snprintf((char *)buf, sizeof(buf), "%.2fKB", (float)info.fsize / 1024);
                }
                else
                {
                    snprintf((char *)buf, sizeof(buf), "%.2fMB", (float)info.fsize / 1024 / 1024);
                }
                lv_table_set_cell_value(table, i, 1, (const char *)buf);
                i++;
            }
        }
    }
    else
    {
        rt_kprintf("f_opendir failed\r\n");
    }

    f_closedir(&dir);
}

/* Parse CSV correction data */
int parse_csv(FIL *fp, float data[][2], int *line)
{
    if (fp == NULL)
    {
        rt_kprintf("Error opening file\n");
        return -1;
    }
    *line = 0;
    char buffer[20];
    memset(buffer, 0, 20);
    while (!f_eof(fp))
    {
        f_gets(buffer, 15, fp);

        if (strlen(buffer) == 0 || buffer[0] == '\n')
        {
            continue;
        }
        if (*line >= 20)
        {
            rt_kprintf("Error: Maximum number of lines exceeded (20)\n");
            return -1;
        }
        if (sscanf(buffer, "%f , %f ", &data[*line][0], &data[*line][1]) != 2)
        {
            rt_kprintf("Error parsing line: %s\n", buffer);
            return -1;
        }
        (*line)++;
        memset(buffer, 0, 20);
    }
    return 0;
}


/* Find range for linear interpolation */
void find_range(float data[][2], int n, float target, int *start, int *end)
{
    *start = -1;
    *end = -1;

    int i = 0;
	
		if(target < data[0][1])		//20260528yyt
		{
						*start = 0;
            *end = 1;
            m = 0;
						return;
		}
		
    for (i = 0; i < n - 1; i++)
    {
        if (target >= data[i][1] && target < data[i + 1][1])
        {
            *start = i;
            *end = i + 1;
            m = 0;
            break;
        }
        if (m == 1)
        {
            *start = 5;
            *end = 6;
            break;
        }
    }
}


/* Linear interpolation correction */
float measurement_correction(float reading_data)
{
    float result;
    int start, end;
    float k;
		
    find_range(correction_50_ppm_data, 7, reading_data, &start, &end);

    if (reading_data > 55.0 || start == -1 || end == -1)
    {
        return reading_data;
    }

    k = ((correction_50_ppm_data[end][0] - correction_50_ppm_data[start][0]) /
         (correction_50_ppm_data[end][1] - correction_50_ppm_data[start][1]));

    result = k * reading_data + (correction_50_ppm_data[start][0] - k * correction_50_ppm_data[start][1]);

    return result;
}


void format_scientific_notation(double value, char *buffer, size_t buffer_size) {
    char temp[32];
    int exponent;
    char sign;
    int num_digits;

    snprintf(temp, sizeof(temp), "%.2E", value);

    char *e_pos = strchr(temp, 'E');
    if (!e_pos)
    {
        snprintf(buffer, buffer_size, "%s", temp);
        return;
    }

    if (sscanf(e_pos, "E%c%d", &sign, &exponent) != 2)
    {
        snprintf(buffer, buffer_size, "%s", temp);
        return;
    }

    num_digits = snprintf(NULL, 0, "%d", exponent);

    snprintf(buffer, buffer_size, "%.*sE%c%d", (int)(e_pos - temp), temp, sign, exponent);
}


int read_50ppm_correction_data(void)
{
    FRESULT error;
    FIL fp;
    int line = 0;
    rt_kprintf("read corrction file\n");

    error = f_open(&fp, "correction_50ppm.ini", FA_READ);
    if (error != FR_OK)
    {
        rt_kprintf("open correction_50ppm.ini file faile:%d\n", error);
        return -1;
    }
    if (parse_csv(&fp, correction_50_ppm_data, &line) == -1)
    {
        f_close(&fp);
        rt_kprintf("close\n");
    }
    f_close(&fp);
    return 0;
}

#define POLY 0x1021
static uint16_t crc_table[256];

void generate_crc_table(uint16_t* table)
{
    for (uint16_t i = 0; i < 256; i++)
    {
        uint16_t crc = i << 8;
        for (uint8_t j = 0; j < 8; j++) {
            if (crc & 0x8000) {
                crc = (crc << 1) ^ POLY;
            } else {
                crc = crc << 1;
            }
        }
        table[i] = crc;
    }
}

uint16_t calculate_crc16(const uint8_t* data, size_t length)
{
    static bool flag = 0;
    if (flag == 0)
    {
        flag = 1;
        generate_crc_table(crc_table);
    }
    uint16_t crc = 0xFFFF;

    for (size_t i = 0; i < length; i++)
    {
        uint8_t table_index = (crc >> 8) ^ data[i];
        crc = (crc << 8) ^ crc_table[table_index];
    }

    return crc;
}
