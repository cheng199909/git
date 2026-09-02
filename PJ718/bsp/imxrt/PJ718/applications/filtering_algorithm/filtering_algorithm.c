// filtering_algorithm.c
#include "filtering_algorithm.h"
#include <math.h>
#include "public.h"   // 引入 g_filter_kalman_q, g_filter_kalman_r

/*** 中位值滤波法 ***/
float midian_flitering(float *raw_data, unsigned int size)
{
    unsigned int i, j;
    float temp;
    for (j = 0; j < size - 1; j++) {
        for (i = 0; i < size - j - 1; i++) {
            if (raw_data[i] > raw_data[i + 1]) {
                temp = raw_data[i];
                raw_data[i] = raw_data[i + 1];
                raw_data[i + 1] = temp;
            }
        }
    }
    return raw_data[(size - 1) / 2];
}

/*** 卡尔曼滤波器（使用全局 Q/R） ***/
float KalmanFilter(float inData)
{
    static float prevData = 0;
    static float p = 10.0;
    float kGain;

    p = p + g_filter_kalman_q;
    kGain = p / (p + g_filter_kalman_r);
    inData = prevData + kGain * (inData - prevData);
    p = (1 - kGain) * p;
    prevData = inData;
    return inData;
}
