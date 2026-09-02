#ifndef  _FILTERING_ALGORITHM_H
#define _FILTERING_ALGORITHM_H

float midian_flitering( float *raw_data,unsigned int size );
float  KalmanFilterAdaptive( float  inData );
float  KalmanFilter( float  inData );
#endif
