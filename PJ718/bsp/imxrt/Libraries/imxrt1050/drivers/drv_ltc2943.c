
/*
 * Copyright (c) 2006-2018, RT-Thread Development Team
 *
 * SPDX-License-Identifier: Apache-2.0
 *
 * Change Logs:
 * Date           Author       Notes
 * 2019-03-14     Hongjitong     the first version.
 */
#include "drv_ltc2943.h" 
#include "fsl_common.h" 

 /* 电量计相关参数 */
static struct rt_i2c_bus_device *bat_gas_guage_i2c_bus = RT_NULL;
#define BAT_I2CBUS_NAME          "i2c3"  /* 连接的I2C总线设备名称 */



 /* LTC2943写函数 */
rt_err_t bat_gas_guage_write(struct rt_i2c_bus_device *bus,rt_uint8_t reg_addr, rt_uint8_t *data, rt_uint32_t data_len)
{
	  rt_size_t result;
	  rt_uint8_t buf[10];
	  rt_memset(buf,0,10);
    buf[0] = reg_addr;
	  rt_memcpy(buf+1,data,data_len);
    if(bus!=RT_NULL) 
		{
				result = rt_i2c_master_send(bus, LTC2943_I2C_ADDRESS, RT_I2C_WR, buf, data_len+1);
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


 /* LTC2943读函数 */
rt_err_t bat_gas_guage_read(struct rt_i2c_bus_device *bus,rt_uint8_t reg_addr, rt_uint8_t *buf, rt_uint32_t len)
{
	     rt_err_t res;
	     if(bus!=RT_NULL) 
		   {
					rt_i2c_master_send(bus, LTC2943_I2C_ADDRESS, RT_I2C_NO_STOP, &reg_addr,1);
					//读取到的内容存入buf
					if(len == rt_i2c_master_recv(bus, LTC2943_I2C_ADDRESS, RT_I2C_RD, buf, len))//地址读数据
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


/*
电池充满时将ACR(Accumulated Charge Register)设置为最大:6800mAh, 时:
Qlsb = 0.34mAh * 50mΩ / Rsense(20mΩ) * M(目前设置为1024)/4096 = 0.17
ACRmax = 9000mAh / 0.17mAh = 52941(0xCECD)
Note:
当电池容量变更时要按上述公式重新计算
*/
void set_ACR(uint8_t *val)
{
	    uint8_t data;
			bat_gas_guage_read(bat_gas_guage_i2c_bus,LTC2943_CONTROL_REG,&data,1);
		  data &=0xff; 
			bat_gas_guage_write(bat_gas_guage_i2c_bus,LTC2943_CONTROL_REG,&data,1); //写入前需要将Control Register B[0]位置1
			bat_gas_guage_write(bat_gas_guage_i2c_bus,LTC2943_ACCUM_CHARGE_MSB_REG,val,2);
			data &=0xfe; 
			bat_gas_guage_write(bat_gas_guage_i2c_bus,LTC2943_CONTROL_REG,&data,1); //写入完成后将Control Register B[0]位置0
}


/* LTC2943初始化 */
void bat_gas_gauge_init(void)
{
	  uint8_t data[2]; 
	  uint8_t value = 0xE8; 
	  //set control register：Automatic Mode=11;Prescaler M=100;ALCC Configure=00;Shutdown=0
    if(bat_gas_guage_write(bat_gas_guage_i2c_bus,LTC2943_CONTROL_REG,&value,1)==RT_EOK)
		{
					//rt_kprintf("LTC2943_CONTROL_REG write done\n");
			    bat_gas_guage_read(bat_gas_guage_i2c_bus,LTC2943_CONTROL_REG,data,1);
			    //rt_kprintf("LTC2943_CONTROL_REG read out:%x\n",data[0]);
			    bat_gas_guage_read(bat_gas_guage_i2c_bus,LTC2943_TEMPERATURE_THRESH_HIGH_REG,data,2);
			    //rt_kprintf("LTC2943_TEMPERATURE_THRESH_HIGH_REG read out:%x,%x\n",data[0],data[1]);
		}
}


static rt_err_t rt1052_ltc2943_init(rt_device_t dev)
{
	   rt_err_t res;
		 bat_gas_guage_i2c_bus = rt_i2c_bus_device_find(BAT_I2CBUS_NAME);
		 if(bat_gas_guage_i2c_bus!=RT_NULL) 
		 {
				 rt_kprintf("bat_gas_guage set i2c bus to %s\r\n", BAT_I2CBUS_NAME);
				 res = RT_EOK; 
		 }
		 else
		 {
					rt_kprintf("bat_gas_guage set failed\r\n");
		 }
     bat_gas_gauge_init();
	   return res; 	
}

static rt_err_t rt1052_ltc2943_open(rt_device_t dev, rt_uint16_t oflag)
{
    return RT_EOK;
}

static rt_err_t rt1052_ltc2943_close(rt_device_t dev) 
{
    return RT_EOK; 
} 

static rt_size_t rt1052_ltc2943_read(rt_device_t dev, rt_off_t pos, void* buffer, rt_size_t size)
{
    return 0; 
}

static rt_size_t rt1052_ltc2943_write(rt_device_t dev, rt_off_t pos, const void* buffer, rt_size_t size)
{
    return 0; 
}



static rt_err_t rt1052_ltc2943_control(rt_device_t dev, int cmd, void *args)
{
    RT_ASSERT(dev != RT_NULL);
    rt_err_t res; 
    switch(cmd)
    {
        case RT_DEVICE_CTRL_LTC2943_GET_VOL: 
        {
             if(bat_gas_guage_read(bat_gas_guage_i2c_bus,LTC2943_VOLTAGE_MSB_REG,(rt_uint8_t*)args,2)==RT_EOK)
					   {
									res = RT_EOK;
						 }
						 else
						 {
						 			res = RT_ERROR;
						 } 
        }
        break;
            
        case RT_DEVICE_CTRL_LTC2943_GET_CUR: 
        {
            if(bat_gas_guage_read(bat_gas_guage_i2c_bus,LTC2943_CURRENT_MSB_REG,(rt_uint8_t*)args,2)==RT_EOK)
						{
									res = RT_EOK;
						}
						else
						{
									res = RT_ERROR;
						}
        }
        break;
        case RT_DEVICE_CTRL_LTC2943_GET_TEM: 
        {
						if(bat_gas_guage_read(bat_gas_guage_i2c_bus,LTC2943_TEMPERATURE_MSB_REG,(rt_uint8_t*)args,2)==RT_EOK)
						{
									res = RT_EOK;
						}
						else
						{
									res = RT_ERROR;
						}
        }
        break;  
        case RT_DEVICE_CTRL_LTC2943_GET_ACR: 
        {
          if(bat_gas_guage_read(bat_gas_guage_i2c_bus,LTC2943_ACCUM_CHARGE_MSB_REG,(rt_uint8_t*)args,2)==RT_EOK)
					{
						    res = RT_EOK;
					}
					else
					{
						    res = RT_ERROR;
          }
				}
        break;		
        case RT_DEVICE_CTRL_LTC2943_SET_ACR: 
        {
           set_ACR((rt_uint8_t*)args);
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
    .init    = rt1052_ltc2943_init, 
    .open    = rt1052_ltc2943_open, 
    .close   = rt1052_ltc2943_close, 
    .read    = rt1052_ltc2943_read,
    .write   = rt1052_ltc2943_write,
    .control = rt1052_ltc2943_control,
};

int rt_hw_ltc2943_init(void)
{
    rt_err_t ret = RT_EOK;
    ret = rt_device_register(&device, "ltc2943", RT_DEVICE_FLAG_RDWR); 
    if(ret != RT_EOK)
    {
        return ret; 
    }
    return RT_EOK; 
}
INIT_DEVICE_EXPORT(rt_hw_ltc2943_init); 
