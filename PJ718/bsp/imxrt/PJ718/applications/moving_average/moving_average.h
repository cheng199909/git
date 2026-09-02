#ifndef MOVING_AVERAGE_H
#define MOVING_AVERAGE_H

#ifdef __cplusplus
extern "C" {
#endif

#include <stdint.h>
#include <stddef.h>

#define BUFFER_SIZE 5

/**
 * @brief 移动平均滤波器结构体
 * 
 * 用于实现固定大小的移动平均滤波，新数据替换旧数据
 */
typedef struct {
    float buffer[BUFFER_SIZE];
    int count;          // 当前数据个数
    float sum;          // 当前数据和（用int32_t防止溢出）
    int size;           // 缓冲区大小
} MovingAverage;

/**
 * @brief 初始化移动平均滤波器
 * 
 * @param ma   指向MovingAverage结构体的指针
 * @param size 期望的缓冲区大小（最大不超过BUFFER_SIZE）
 */
void moving_average_init(MovingAverage *ma, int size);

/**
 * @brief 添加新数据并返回当前平均值
 * 
 * @param ma        指向MovingAverage结构体的指针
 * @param new_value 新数据值
 * @return float    当前数据的移动平均值
 */
float moving_average_add(MovingAverage *ma, float new_value);

/**
 * @brief 获取当前数据的移动平均值（不添加新数据）
 * 
 * @param ma 指向MovingAverage结构体的指针
 * @return float 当前数据的移动平均值，如果没有数据返回0.0
 */
float moving_average_get_current(MovingAverage *ma);

/**
 * @brief 清空滤波器数据
 * 
 * @param ma 指向MovingAverage结构体的指针
 */
void moving_average_clear(MovingAverage *ma);


void moving_average_print(MovingAverage *ma, const char *tag);

#ifdef __cplusplus
}
#endif

#endif /* MOVING_AVERAGE_H */
