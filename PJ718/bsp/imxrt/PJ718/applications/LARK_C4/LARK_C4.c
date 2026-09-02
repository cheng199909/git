#include "LARK_C4.h"
#include "drv_uart.h"
#include "fsl_lpuart.h"
#include <string.h>
#include <stdio.h>
#include "LRC.h"
#include "IR_app.h"
#include "MainTask.h"
#include "io_pwm.h"
#include "./delay/core_delay.h" 
#include <math.h>
#include "parameter.h"
#include "io_control.h"
#include "public.h"
#include "data_process.h"

LARK_Sensor sensor;
rt_thread_t sensor_thread;
#define CF4_UART_NAME            "uart2"      /* 串口设备名称--CF4*/ 


/*--------------------- ASCII转数值工具函数 ----------------------*/
static uint32_t _ascii_to_uint32(const uint8_t* data, uint8_t len) 
{
    uint32_t value = 0;
    for (uint8_t i = 0; i < len; i++) 
	  {
        if (data[i] >= '0' && data[i] <= '9') 
				{
            value = value * 10 + (data[i] - '0');
        }
    }
    return value;
}

/*--------------------- 命令帧构造函数 ----------------------*/
static uint8_t _build_text_cmd(LARK_Sensor* sensor, const char* cmd, const char* params, uint8_t* buf) 
{
    uint8_t pos = 0;
    
    // 地址字节（外部设备→传感器需加0x80）
    buf[pos++] =  0x80;
    
    // 命令主体
    strncpy((char*)buf+1,cmd,strlen(cmd));

//    // 参数处理
//    if (params != NULL) 
//		{
//        buf[pos++] = ' '; // 参数分隔符
//        while (*params != '\0') 
//				{
//            buf[pos++] = *params++;
//        }
//    }
    
    // 结束符CR
    //buf[pos++] = 0x0D;
    return strlen((char*)buf);
}
															

/*--------------------- 初始化传感器 ----------------------*/
void LARK_Init(LARK_Sensor* sensor,  LARK_HAL* hal) 
{
    // 参数有效性检查
    if (sensor == NULL || hal == NULL) 
		{
        // 无效输入，可选择记录错误或直接返回（此处不做处理）
        return;
    }

    // 硬件抽象层绑定
    sensor->hal = hal;

    // 初始化核心参数
    sensor->address = 1;                      // 默认设备地址1
    sensor->comm_mode = LARK_TEXT_MODE;       // 假设UART为默认通信模式
    sensor->calib_state = CALIB_NONE;
    sensor->last_op_timestamp = 0;            // 初始化为无操作时间戳

    // 初始化传感器数据
    sensor->data.temperature = 0.0f;
    sensor->data.pressure = 0;
    sensor->data.concentration = 0.0f;

    // 初始化标定参数
    sensor->calibration.span_ppm = 0;
    sensor->calibration.zero_ref = 0;

    // 初始化错误管理
    sensor->error_code = LARK_OK;     // 初始无错误
    sensor->is_connected = 0;         // 初始未连接

    // 执行硬件层初始化
    if (sensor->hal->uart_init != NULL) 
		{
        sensor->hal->uart_init();     // 执行UART外设初始化
    }
}

/**
 * @brief 从传感器返回的数据中提取 0x4E 和 0x0D 之间的数据
 * 
 * @param input_buf 输入的数据缓冲区
 * @param input_len 输入数据的长度
 * @param output_buf 输出的数据缓冲区
 * @return int 返回提取的数据长度，失败返回 -1
 */
int extract_sn_data(const uint8_t *input_buf, int input_len, uint8_t *output_buf) 
{
    int i;
    int start_index = -1;
    int end_index = -1;

    // 遍历输入缓冲区
    for (i = 0; i < input_len; i++) 
	  {
        // 查找 0x4E
        if (input_buf[i] == 0x4E) 
				{
            start_index = i + 1; // 下一个字节开始
        }
        // 查找 0x0D
        if (input_buf[i] == 0x0D && start_index != -1) 
				{
            end_index = i; // 找到结束标志
            break; // 找到后退出循环
        }
    }

    // 检查是否找到有效的范围
    if (start_index != -1 && end_index != -1 && end_index > start_index) 
		{
        int data_length = end_index - start_index; // 计算数据长度
        memcpy(output_buf, &input_buf[start_index], data_length); // 拷贝数据到输出缓冲区
        output_buf[data_length] = 0; // 添加字符串结束符（可选）
        return data_length; // 返回有效数据长度
    }
    
    return -1; // 未找到有效数据
}

/*--------------------- 连接发现（广播） ----------------------*/
LARK_ErrorCode LARK_Discover(LARK_Sensor* sensor) 
{
	  rt_kprintf("LARK_DISCOVERY.....\n");
	  uint8_t i = 0;
	  uint8_t cmd[] = {0x80, 0x3A, 0x52, 0x2F, 0x43, 0x0D};  //连接发现请求
		uint8_t resp_buf[32];
		memset(resp_buf,0,32);
	  rt_kprintf("send cmd:\n");
		for(i=0;i<sizeof(cmd);i++)
	  rt_kprintf("%.2X ",cmd[i]);
    // 发送广播命令
    if (!sensor->hal->cf4_uart_tx(cmd,6)) 
		{
        sensor->error_code = ERR_CMD_TIMEOUT;
        return ERR_CMD_TIMEOUT;
    }
    rt_kprintf("\n");
    int16_t resp_len = sensor->hal->cf4_uart_rx(sensor,resp_buf, sizeof(resp_buf),500,100);//500,100 
		rt_kprintf("resp_len:%d\n",resp_len);
		for(i=0;i<resp_len;i++)
	  rt_kprintf("%.2X ",resp_buf[i]);
		rt_kprintf("\n");

    if (resp_len <= 0 || resp_buf[0] != 0x00 || resp_buf[1] != 0x3A)
		{
			  rt_kprintf("LARK Discovery failed\n");
        sensor->error_code = ERR_LARK_DISCOVERY_FAILED;
        return ERR_LARK_DISCOVERY_FAILED;
    }
		memset(sensor->info.dev_sn,0,sizeof(sensor->info.dev_sn));
		uint8_t len = extract_sn_data(resp_buf,resp_len,(uint8_t*)sensor->info.dev_sn);
    rt_kprintf("\nsensor detected\n");
		// 如果您需要输出字符形式，可以根据需要进行条件判断
		rt_kprintf("LARK_Discover SN:-> ");
		for ( i = 0; i < len; i++ )
		{
				if(sensor->info.dev_sn[i] >= 32 && sensor->info.dev_sn[i] <= 126) // 只打印可打印ASCII字符
				{
						rt_kprintf("%c", sensor->info.dev_sn[i]);
				}
				else
				{
						rt_kprintf(" "); // 用 表示不可打印字符
				}
		}
		rt_kprintf("\n");
    sensor->is_connected = 1;
    sensor->last_op_timestamp =  rt_tick_get();
    return LARK_OK;
}

/*--------------------- 连接分配（分配地址） ----------------------*/
LARK_ErrorCode LARK_AssignAddress(LARK_Sensor* sensor, uint8_t new_addr)
{
	  rt_kprintf("LARK ASSIGNING ADDRESS......\n");
    uint8_t cmd_buf[64],i,cmd_len;
    memset(cmd_buf,0,sizeof(cmd_buf));
	  cmd_buf[0] = new_addr;
	  //1.构造连接分配请求命令
	  sprintf((char*)cmd_buf+1,"%s",":R/A/");
	  strncat( (char*)cmd_buf+1+strlen(":R/A/"),(char*)sensor->info.dev_sn,strlen((char*)sensor->info.dev_sn));
    cmd_len = 1+strlen(":R/A/")+strlen((char*)sensor->info.dev_sn);
	  // 设置结束符
		cmd_buf[cmd_len + 1] = 0x0D; // 确保有足够的空间
		cmd_buf[cmd_len + 2] = 0x00;  // 添加字符串结束符（可选）或其他需要的终止符
	  //调试输出
	  rt_kprintf("AssignAddress command:->");
	  for(i=0;i<cmd_len+2;i++)
    {
				rt_kprintf("%.2X ",cmd_buf[i]);
		}	
    rt_kprintf("\n");
    //2.发送命令
    if (!sensor->hal->cf4_uart_tx(cmd_buf, cmd_len+2)) 
		{
			  rt_kprintf("LARK ASSIGNING ADDRESS FAILED\n");
			  sensor->error_code = ERR_CMD_TIMEOUT;
        return ERR_CMD_TIMEOUT;
    }

    //3.接收响应 
    uint8_t resp_buf[32];
    int16_t resp_len = sensor->hal->cf4_uart_rx(sensor,resp_buf, sizeof(resp_buf),500,100);
    if (resp_len <= 0 || resp_buf[0] != 01 || resp_buf[1] != 0x3A) 
		{
        sensor->error_code = ERR_LARK_ASSIGN_ADDR_FAILED;
        return ERR_LARK_ASSIGN_ADDR_FAILED;
    }
		rt_kprintf("Assign address:\n");
    for(i=0;i<resp_len;i++)
    {
				rt_kprintf("%.2X ",resp_buf[i]);
		}
    sensor->address = new_addr;
    sensor->last_op_timestamp = rt_tick_get(); 
    return LARK_OK;
}

#define MAX_FIELDS 7
#define MAX_FIELD_LENGTH 16
/**
 * @brief 从原始应答数据中提取传感器信息
 * @param raw_data 十六进制原始数据（包含空格分隔的HEX字符串）
 * @param info 输出解析后的传感器信息
 * @return 0成功，-1无效头，-2字段数量不足，-3数据格式错误
 */
void parse_sensor_data(uint8_t *data, int length, LARK_Sensor* sensor) 
{
    char temp_buffer[256]; // 临时缓冲区用于存储字符串
    int temp_index = 0;

    // 将字节流转换为字符串
    for (int i = 0; i < length; i++) 
	 {
        // 以 ASCII 字符的形式存储
        if (data[i] != 0x0D) {
            temp_buffer[temp_index++] = data[i];
        }
    }
    temp_buffer[temp_index] = '\0'; // 添加字符串结束符

    // 将字符串按 '/' 分割
    char *token = strtok(temp_buffer, "/");
    int field_index = 0;
    
    // 提取各字段数据
    while (token != NULL && field_index < MAX_FIELDS) 
		{
        switch (field_index) 
				{
            case 0:
                //特殊帧头丢弃 
                break;
            case 1:
                strncpy((char*)sensor->info.type_name, token, MAX_FIELD_LENGTH - 1);
                sensor->info.type_name[MAX_FIELD_LENGTH - 1] = '\0';
						    rt_kprintf("type_name:%s\n",sensor->info.type_name);
                break;
            case 2:
                strncpy((char*)sensor->info.dev_sn, token, MAX_FIELD_LENGTH - 1);
                sensor->info.dev_sn[MAX_FIELD_LENGTH - 1] = '\0';
						    rt_kprintf("dev_sn:%s\n",sensor->info.dev_sn);
                break;
            case 3:
                strncpy((char*)sensor->info.Production_data, token, MAX_FIELD_LENGTH - 1);
                sensor->info.Production_data[MAX_FIELD_LENGTH - 1] = '\0';
						    rt_kprintf("Production_data:%s\n",sensor->info.Production_data);
                break;
            case 4:
                strncpy((char*)sensor->info.warranty_expire_date, token, MAX_FIELD_LENGTH - 1);
                sensor->info.warranty_expire_date[MAX_FIELD_LENGTH - 1] = '\0';
						    rt_kprintf("warranty_expire_date:%s\n", sensor->info.warranty_expire_date);
                break;
						case 5:
								strncpy((char*)sensor->info.reading_unit_name, token, MAX_FIELD_LENGTH - 1);
								sensor->info.reading_unit_name[MAX_FIELD_LENGTH - 1] = '\0';
								rt_kprintf("reading_unit_name:%s\n", sensor->info.reading_unit_name);
						    break;
						case 6:
								strncpy((char*)sensor->info.range, token, MAX_FIELD_LENGTH - 1);
								sensor->info.range[MAX_FIELD_LENGTH - 1] = '\0';
								rt_kprintf("range:%s\n", sensor->info.range);
						    break;
        }
        token = strtok(NULL, "/");
        field_index++;
    }

    // 处理最后一个字段，即 2F 和 0D 之间的数据
    if (field_index == MAX_FIELDS) 
		{
        strncpy((char*)sensor->info.Minimum_cali_value, token, MAX_FIELD_LENGTH - 1);
        sensor->info.Minimum_cali_value[MAX_FIELD_LENGTH - 1] = '\0';
			  rt_kprintf("Minimum_cali_value:%s\n", sensor->info.Minimum_cali_value);
    }
}



LARK_ErrorCode LARK_GetSensorInfo(LARK_Sensor* sensor,uint8_t addr) 
{
	  rt_kprintf("LARK GETTING SENSOR INFO......\n");
		uint8_t i = 0;
	  uint8_t cmd[] = {addr,0x3A,0x3F,0x2F,0x34,0x2F,0x35,0x2F,0x36,0x2F,0x37,0x2F,0x31,0x31,0x2F,0x31,0x32,0x2F,0x32,0x34,0x0D};  //查询信息
		uint8_t resp_buf[64];
		memset(resp_buf,0,sizeof(resp_buf));
	  rt_kprintf("send cmd:\n");
		for(i=0;i<sizeof(cmd);i++)
	  rt_kprintf("%.2X ",cmd[i]);
    // 发送命令
    if (!sensor->hal->cf4_uart_tx(cmd,sizeof(cmd))) 
		{
        sensor->error_code = ERR_CMD_TIMEOUT;
        return ERR_CMD_TIMEOUT;
    }
    rt_kprintf("\n");

    int16_t resp_len = sensor->hal->cf4_uart_rx(sensor,resp_buf, sizeof(resp_buf),500,100);  //500,100 
		rt_kprintf("LARK_GetSensorInfo resp_len:%d\n",resp_len);
		for(i=0;i<resp_len;i++)
	  rt_kprintf("%.2X ",resp_buf[i]);
		rt_kprintf("\n");

    if (resp_len <= 0 || resp_buf[0] != 0x01 || resp_buf[1] != 0x3A)
		{
        sensor->error_code = ERR_INVALID_RESPONSE;
        return ERR_INVALID_RESPONSE;
    }
		 
		parse_sensor_data(resp_buf,resp_len, sensor); 
    
		rt_kprintf("\n");
    sensor->is_connected = 1;
    sensor->last_op_timestamp =  rt_tick_get(); 
    return LARK_OK;
}

/*--------------------- 获取传感器数据  ----------------------*/
LARK_ErrorCode LARK_GetSensorData(LARK_Sensor* sensor) 
{
    uint8_t cmd_buf[32];
    uint8_t cmd_len = _build_text_cmd(sensor, ":DD/", "395/401", cmd_buf);

    // 发送命令
    if (!sensor->hal->cf4_uart_tx(cmd_buf, cmd_len)) 
		{
        sensor->error_code = ERR_CMD_TIMEOUT;
        return ERR_CMD_TIMEOUT;
    }

    // 接收响应（超时1.5秒）
    uint8_t resp_buf[32];
    int16_t resp_len = sensor->hal->cf4_uart_rx(sensor,resp_buf, sizeof(resp_buf),1, 1500);
    if (resp_len < 20 || resp_buf[1] != sensor->address || resp_buf[2] != 0x3A || resp_buf[3] != 0x26) 
		{
        sensor->error_code = ERR_INVALID_RESPONSE;
        return ERR_INVALID_RESPONSE;
    }

    // 解析温度（示例数据位置：第6-10字节）
    sensor->data.temperature = (float)(_ascii_to_uint32((uint8_t*)resp_buf, 5) / 100.0) - 273.15;

    // 解析气压（示例数据位置：第11-15字节）
    sensor->data.pressure = _ascii_to_uint32((uint8_t*)resp_buf, 5) * 10;

    // 解析浓度（示例数据位置：第16-20字节）
    sensor->data.concentration = (float)_ascii_to_uint32((uint8_t*)resp_buf, 5) / 1000.0;

    return LARK_OK;
}

/*--------------------- 零点标定 ----------------------*/
LARK_ErrorCode LARK_ZeroCalibration(LARK_Sensor* sensor) 
{
    uint8_t cmd_buf[] = {sensor->address | 0x80, ':', 'Z', 0x0D};
    
    // 发送命令
    if (!sensor->hal->cf4_uart_tx(cmd_buf, sizeof(cmd_buf))) 
		{
        sensor->error_code = ERR_CMD_TIMEOUT;
        return ERR_CMD_TIMEOUT;
    }

    // 接收响应（超时3秒）
    uint8_t resp_buf[32];
    int16_t resp_len = sensor->hal->cf4_uart_rx(sensor,resp_buf, sizeof(resp_buf),1,300);
    if (resp_len <= 0 || resp_buf[0] != '0') { // 验证状态码
        sensor->error_code = ERR_CALIB_FAILED;
        return ERR_CALIB_FAILED;
    }

    sensor->calib_state = CALIB_ZERO_DONE;
    return LARK_OK;
}

/*--------------------- 模式切换 ----------------------*/
LARK_ErrorCode LARK_SwitchMode(LARK_Sensor* sensor, LARK_CommMode new_mode) 
{
    uint8_t cmd_buf[32];
    if (new_mode == LARK_TEXT_MODE) 
		{
        cmd_buf[0] = sensor->address | 0x80;
        cmd_buf[1] = ':';
        cmd_buf[2] = 'B'; // 切换到文本模式
    } 
		else 
		{
        cmd_buf[0] = sensor->address | 0x80;
        cmd_buf[1] = ':';
        cmd_buf[2] = 'M'; // 切换到二进制模式
    }
    cmd_buf[3] = 0x0D;

    // 发送命令
    if (!sensor->hal->cf4_uart_tx(cmd_buf, sizeof(cmd_buf))) 
		{
        sensor->error_code = ERR_CMD_TIMEOUT;
        return ERR_CMD_TIMEOUT;
    }

    // 接收应答（应为:#）
    uint8_t resp_buf[32];
    int16_t resp_len = sensor->hal->cf4_uart_rx(sensor,resp_buf, sizeof(resp_buf),1,500);
    if (resp_len != 3 || resp_buf[0] != 0x23) 
		{
        sensor->error_code = ERR_INVALID_RESPONSE;
        return ERR_INVALID_RESPONSE;
    }

    sensor->comm_mode = new_mode;
    return LARK_OK;
}



static uint8_t CF4_uart_tx(const uint8_t* data, uint16_t len) 
{
    int send_len = 0;
    
    send_len = rt_device_write(sensor.hal->serial_cf4, 0, data , len);
		rt_kprintf(" send_len:%d\n",send_len);
    return send_len;
}



static rt_err_t cf4_uart_input(rt_device_t dev, rt_size_t size)
{
    rt_sem_release(sensor.hal->rx_sem);
    return RT_EOK;
}



static int CF4_uart_rx(LARK_Sensor* Sensor,uint8_t *buf, int bufsz, int timeout, int bytes_timeout)
{
    int len = 0;
    while(1)
    {
			  rt_sem_control(Sensor->hal->rx_sem, RT_IPC_CMD_RESET, RT_NULL);
        int rc = rt_device_read(Sensor->hal->serial_cf4, 0, buf + len, bufsz);
        if(rc > 0)
        {
            timeout = bytes_timeout;
            len += rc;
            bufsz -= rc;
            if(bufsz == 0)
                break;
            continue;
        }
        if(rt_sem_take(Sensor->hal->rx_sem, rt_tick_from_millisecond(timeout)) != RT_EOK)
            break;
        timeout = bytes_timeout;
    }
    return len;
}



static void CF4_uart_init(void) 
{
     sensor.hal->rx_sem = rt_sem_create("cf4 rx_sem",0,RT_IPC_FLAG_FIFO);
	   if(sensor.hal->rx_sem)
		 {
				rt_kprintf("cf4 rx_sem created!\n" );
		 }

		 /* 查找串口设备 */
     sensor.hal->serial_cf4 = rt_device_find(CF4_UART_NAME);
     if (!sensor.hal->serial_cf4)
     {
        rt_kprintf("find %s failed!\n", CF4_UART_NAME);
        while(1){rt_thread_mdelay(700);};
     }
		 else
		 {
				rt_kprintf("Found %s!\n",CF4_UART_NAME);
		 }

		 /* 以读写和使能中断方式打开串口设备 */
     rt_device_open(sensor.hal->serial_cf4, RT_DEVICE_OFLAG_RDWR | RT_DEVICE_FLAG_INT_RX);
		 /* 设置数据接收回调函数 */
		 rt_device_set_rx_indicate(sensor.hal->serial_cf4,sensor.hal->cf4_uart_input); 
}



LARK_HAL CF4_hal = 
{
    .uart_init = CF4_uart_init,
    .cf4_uart_tx = CF4_uart_tx,
    .cf4_uart_input = cf4_uart_input,
	  .cf4_uart_rx = CF4_uart_rx
};



void sensor_task_entry(void *parameter) 
{
    LARK_Init(&sensor, &CF4_hal);
    
    // 连接发现
    if (LARK_Discover(&sensor) != LARK_OK) 
    {
        // 处理错误
        rt_kprintf("Discovery failed!\n");
        return;
    }
    
    // 分配地址
    if (LARK_AssignAddress(&sensor, 0x81) != LARK_OK) 
    {
        // 处理错误
        rt_kprintf("Address assignment failed!\n");
        return;
    }
		
		if(LARK_GetSensorInfo(&sensor, 0x81) != LARK_OK)
		{
		    // 处理错误
        rt_kprintf("GetSensorInfo  failed!\n");
        return;
		}
    while(1)
		{
//				// 获取数据
//				if (LARK_GetSensorData(&sensor) == LARK_OK) 
//				{
//						rt_kprintf("Temperature: %.2f C\n", sensor.data.temperature);
//				} else {
//						rt_kprintf("Failed to get sensor data!\n");
//				}
				rt_thread_mdelay(20);
		}
}


 
int CF4_task(void) 
{
	  rt_kprintf("Create CF4 task\n");
     // 创建任务
    sensor_thread = rt_thread_create("sensor_task",   // 任务名称
                                                 sensor_task_entry, // 任务入口函数
                                                 RT_NULL,           // 任务入口函数参数
                                                 1024,              // 任务堆栈大小
                                                 10,                // 任务优先级
                                                 100);               // 任务时间片

    if (sensor_thread != RT_NULL) 
    {
        rt_thread_startup(sensor_thread); // 启动任务
    }
		return 0;
}