#include <stdio.h>
#include <string.h>
#include <rtthread.h>
#include <rtdevice.h>
#include "moving_average.h"


void moving_average_init(MovingAverage *ma, int size) 
{
    if (size > BUFFER_SIZE) 
        size = BUFFER_SIZE;
    memset(ma->buffer, 0, sizeof(ma->buffer));
    ma->count = 0;
    ma->sum = 0;
    ma->size = size;
}

float moving_average_get_current(MovingAverage *ma) 
{
    return (ma->count > 0) ? (ma->sum / ma->count) : 0;
}


float moving_average_add(MovingAverage *ma, float new_value) 
{
    if (ma->count < ma->size) 
    {
        // 缓冲区未满：直接添加到末尾
        ma->buffer[ma->count] = new_value;
        ma->sum += new_value;
        ma->count++;
    } 
    else 
    {
        // 缓冲区已满：移除最旧数据（索引0），数据前移
        float oldest = ma->buffer[0];
        ma->sum -= oldest;
        
        // 数据向前移动一位
        memmove(ma->buffer, ma->buffer + 1, (ma->size - 1) * sizeof(float));
        
        // 新数据添加到末尾
        ma->buffer[ma->size - 1] = new_value;
        ma->sum += new_value;
    }
    
    return moving_average_get_current(ma);
}


void moving_average_clear(MovingAverage *ma) 
{
    moving_average_init(ma, ma->size);
}


//  打印缓冲区内容（用于调试）
void moving_average_print(MovingAverage *ma, const char *tag) 
{
    rt_kprintf("%s: [", tag);
    for (int i = 0; i < ma->count; i++) 
    {
        rt_kprintf("%.2f", ma->buffer[i]);
        if (i < ma->count - 1) rt_kprintf(", ");
    }
    rt_kprintf("] Average: %.2f\n", moving_average_get_current(ma));
}