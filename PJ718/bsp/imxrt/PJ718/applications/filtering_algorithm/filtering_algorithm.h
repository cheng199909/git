#ifndef  _FILTERING_ALGORITHM_H
#define _FILTERING_ALGORITHM_H

#include <stdint.h>

float midian_flitering( float *raw_data,unsigned int size );
float  KalmanFilterAdaptive( float  inData );
float  KalmanFilter( float  inData );

/* 精准档：差>DzJump 当拍跟随；差<DzBand 进窗。与上一笔完全相同则丢弃。窗长 DzN 默认 11、最大 21，取中间几个平均。thr 为累积和门槛 h */
void DeadzoneLockReset(void);
float DeadzoneLockFilter(float raw, float thr, uint8_t need);
#endif
