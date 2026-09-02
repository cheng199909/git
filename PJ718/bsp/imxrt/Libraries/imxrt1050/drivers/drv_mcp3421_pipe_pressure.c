/*
 * Copyright (c) 2006-2018, RAYGE INSTRUMENT
 *
 *
 * Change Logs:
 * Date           Author       Notes
 * 2023-08-16     WANGHONGYE  the first version
 */

#include <rthw.h>
#include <rtthread.h>
#include "string.h"
#include "drv_pin.h"
#include "fsl_iomuxc.h"
#include "fsl_gpio.h"
#include "pad_config.h"
#include "board.h"
#include "./delay/core_delay.h"  
#include "drv_mcp3421_pipe_pressure.h"




 /* 压力传感器相关参数 */
static struct rt_i2c_bus_device  *pipe_pressure_i2c_bus = RT_NULL;
#define PRESSURE_I2CBUS_NAME          "i2c1"  /* 连接的I2C总线设备名称 */



 /* MCP3421写函数 */
rt_err_t mcp3421_write(struct rt_i2c_bus_device *bus, rt_uint8_t *data, rt_uint32_t data_len)
{
	  rt_size_t result;

    if(bus!=RT_NULL) 
		{
				result = rt_i2c_master_send(bus, MCP3421_I2C_ADDRESS, RT_I2C_WR, data, data_len);
				if (result == (data_len+1))
				{
						return RT_EOK;       
				}
				else
				{
						return RT_ERROR;       
				}
		}
		else
		{
				return RT_ERROR;   
		}
}


 /* MCP3421读函数 */
rt_err_t mcp3421_read(struct rt_i2c_bus_device *bus,rt_uint8_t *buf, rt_uint32_t len)
{
	     rt_err_t res;
	     if(bus!=RT_NULL) 
		   {
						//读取到的内容存入buf
						if(len == rt_i2c_master_recv(bus, MCP3421_I2C_ADDRESS,RT_I2C_RD,buf,len))//地址读数据
						{
								res = RT_EOK;
						}
						else
						{
								res =  RT_ERROR;
						}
			  }
			 return res;
}







/* mcp3421初始化 */
static rt_err_t _mcp3421_init(rt_device_t dev)
{
	   rt_err_t res;
		 pipe_pressure_i2c_bus = rt_i2c_bus_device_find(PRESSURE_I2CBUS_NAME);
		 if(pipe_pressure_i2c_bus!=RT_NULL) 
		 {
				 rt_kprintf("pressure sensor i2c bus to %s\r\n", PRESSURE_I2CBUS_NAME);
				 res = RT_EOK; 
		 }
		 else
		 {
					rt_kprintf("pressure sensor i2c set failed\r\n");
		 }
     
	   return res; 	
}

static rt_err_t _mcp3421_open(rt_device_t dev, rt_uint16_t oflag)
{
    return RT_EOK; 
}

static rt_err_t _mcp3421_close(rt_device_t dev) 
{
    return RT_EOK; 
} 

static rt_size_t _mcp3421_read(rt_device_t dev, rt_off_t pos, void* buffer, rt_size_t size)
{
    return 0; 
}

static rt_size_t _mcp3421_write(rt_device_t dev, rt_off_t pos, const void* buffer, rt_size_t size)
{
    return 0; 
}



static rt_err_t _mcp3421_control(rt_device_t dev, int cmd, void *args )
{
    RT_ASSERT(dev != RT_NULL);
    rt_err_t res; 
    switch(cmd)
    {
        case RT_DEVICE_CTRL_MCP3421_GET_DATA: 
							{
									 if(mcp3421_read(pipe_pressure_i2c_bus,(rt_uint8_t*)args,4)==RT_EOK)
									 {
												res = RT_EOK;
									 }
									 else
									 {
												res = RT_ERROR;
									 } 
							}
							break;
				case RT_DEVICE_CTRL_MCP3421_SET_DATA:
							{
									 if(mcp3421_write(pipe_pressure_i2c_bus,(rt_uint8_t*)args,1)==RT_EOK)
									 {
												res = RT_EOK;
									 }
									 else
									 {
												res = RT_ERROR;
									 }  
							}
							break;
        default:
            return RT_EINVAL; 
    }
    return res; 
}

static struct rt_device device = 
{
    .type    = RT_Device_Class_Sensor, 
    .init    = _mcp3421_init, 
    .open    = _mcp3421_open, 
    .close   = _mcp3421_close, 
    .read    = _mcp3421_read,
    .write   = _mcp3421_write,
    .control = _mcp3421_control, 
};



int rt_hw_mcp3421_init(void)
{
    rt_err_t ret = RT_EOK;
    ret = rt_device_register(&device, "mcp3421", RT_DEVICE_FLAG_RDWR); 
    if(ret != RT_EOK)
    {
        return ret; 
    }
    return RT_EOK; 
}
INIT_DEVICE_EXPORT(rt_hw_mcp3421_init); 

