#ifndef _LARK_C4_H
#define _LARK_C4_H
#include <string.h>
#include <stdio.h>
#include "public.h"
#include <stdint.h>
#include <string.h>
#include "drv_uart.h"
#include <rtthread.h>
#include <rtdevice.h>
/*--------------------- 类型定义 ----------------------*/
typedef enum 
{
    LARK_TEXT_MODE = 0,
    LARK_BINARY_MODE
} LARK_CommMode;

typedef enum
{
    CALIB_NONE = 0,
    CALIB_ZERO_DONE,
    CALIB_SPAN_DONE,
    CALIB_ACTIVATED
} LARK_CalibState;

typedef enum 
{
    LARK_OK = 0,
	  ERR_CMD_TIMEOUT,
    ERR_LARK_DISCOVERY_FAILED,
    ERR_LARK_ASSIGN_ADDR_FAILED,
    ERR_INVALID_RESPONSE,
    ERR_CALIB_FAILED
} LARK_ErrorCode;


typedef struct lark_sensor LARK_Sensor;
/*--------------------- 硬件抽象层接口 ----------------------*/
typedef struct 
{
	  rt_device_t serial_cf4;
	  rt_sem_t rx_sem;
    // 串口初始化函数指针
    void (*uart_init)(void);
    // 数据发送函数指针
    uint8_t (*cf4_uart_tx)(const uint8_t* data, uint16_t len);
	  int (*cf4_uart_rx)(LARK_Sensor* Sensor,uint8_t *buf, int bufsz, int timeout, int bytes_timeout);
    // 数据接收函数指针
    rt_err_t (*cf4_uart_input)(rt_device_t dev, rt_size_t size);
} LARK_HAL;

/*--------------------- 传感器核心结构体 ----------------------*/
struct lark_sensor
{
    // 核心参数
    uint8_t address;            // 传感器地址（1-127）
    LARK_CommMode comm_mode;    // 当前通信模式
    LARK_CalibState calib_state;// 标定状态
    uint32_t last_op_timestamp; // 最后操作时间戳（ms）
    
    // 传感器数据
    struct 
	  {
        float temperature;      // 温度（℃）
        uint32_t pressure;      // 气压（Pa）
        float concentration;    // 气体浓度（ppm）
    } data;
    
		// 传感器信息
    struct 
	  {
        char dev_sn[16];    // DEV SN  
        char type_name[16];
        char Production_data[16];
        char warranty_expire_date[16];
				char reading_unit_name[16];
				char range[16];
				char Minimum_cali_value[16];
    } info;
		
    // 标定参数
    struct 
		{
        uint32_t span_ppm;      // SPAN标定浓度
        uint16_t zero_ref;      // 零点参考值
    } calibration;

    // 错误管理
    LARK_ErrorCode error_code;  // 最新错误码
    uint8_t is_connected;       // 连接状态（0-未连接，1-已连接）
    
    // 硬件抽象层接口
    LARK_HAL* hal;        // 硬件操作函数指针
};




#endif 
