
/*
 * Copyright (c) 2006-2018, RT-Thread Development Team
 *
 * SPDX-License-Identifier: Apache-2.0
 *
 * Change Logs:
 * Date           Author       Notes
 * 2019-03-14     Hongjitong     the first version.
 */
#include "drv_rtc_rx8010.h"
#include "fsl_common.h"
#include "fsl_snvs_hp.h"
#include "fsl_snvs_lp.h"
#include <time.h>
#include "public.h"
#include "rtc.h"
#include "integer.h"

rt_device_t i2c_dev;

/* cached RTC time for FatFS get_fattime() — updated by get_timestamp() */
static struct tm g_fat_tm = {0};
static rt_bool_t g_fat_tm_valid = RT_FALSE;

#ifdef RT_USING_RX8010_RTC

#if defined(FSL_SDK_DISABLE_DRIVER_CLOCK_CONTROL) && FSL_SDK_DISABLE_DRIVER_CLOCK_CONTROL
    #error "Please don't define 'FSL_SDK_DISABLE_DRIVER_CLOCK_CONTROL'!"
#endif




static rt_uint8_t bcd2bin(uint8_t data)
{
	int i=0;
	rt_uint8_t ret_Val = 0;
	rt_uint8_t mask[4] = {0x01,0x02,0x04,0x08};
//LOW	
	for(i=0;i<4;i++)
	{
		if(mask[i]&data)
		{
				ret_Val+=mask[i];					
		}
	}
//HIGH
  for(i=0;i<4;i++)
	{
		if(mask[i]&(data>>4))
		{
			ret_Val+=(mask[i]*10);							
		}
	}
	return ret_Val;	
}


rt_uint8_t bin2bcd(rt_uint8_t data)
{
	return (((data/10)<<4)|(data%10));
}




//----------------------------------------------------------------------
// rx8010_read_reg()
// reads a rx8010 register (see Register defines)
// See also rx8010_read_regs() to read multiple registers.
//
//----------------------------------------------------------------------
static int rx8010_read_regs(struct rt_i2c_bus_device *bus,rt_uint8_t len, rt_uint8_t *buf)
{
	if((rt_i2c_master_send(bus, RX8010_ADDR_7BIT, RT_I2C_WR, &buf[0], 1))>=0)
	{
		 //return RT_EOK;
	}
	else
  {
			return -RT_ERROR;
  }
  memset(buf,0,len);
	if((rt_i2c_master_recv(bus, RX8010_ADDR_7BIT, RT_I2C_RD, buf, len))>=0)
	{
		return RT_EOK;
	}
  else
  {
		return -RT_ERROR;
  }
}



static int rx8010_read_reg(struct rt_i2c_bus_device *bus,rt_uint8_t len, rt_uint8_t *buf)
{
		struct rt_i2c_msg msgs;
    msgs.addr = RX8010_ADDR_7BIT;
    msgs.flags = RT_I2C_RD;
    msgs.buf = buf;
    msgs.len = len;

    if (rt_i2c_transfer(bus, &msgs, 1) == 1)
    {
        return RT_EOK;
    }
    else
    {
        return -RT_ERROR;
    }
}


//----------------------------------------------------------------------
// rx8010_write_reg()
// writes a rx8010 register (see Register defines)
// See also rx8010_write_regs() to write multiple registers.
//
//----------------------------------------------------------------------
static int rx8010_write_reg(struct rt_i2c_bus_device *bus, rt_uint8_t len, rt_uint8_t *data)
{	
		struct rt_i2c_msg msgs;
    msgs.addr = RX8010_ADDR_7BIT;
    msgs.flags = RT_I2C_WR;
    msgs.buf = data;
    msgs.len = len;

    if (rt_i2c_transfer(bus, &msgs, 1) == 1)
    {
        return RT_EOK;
    }
    else
    {
        return -RT_ERROR;
    }
}


int rx8010_write_regs(struct rt_i2c_bus_device *bus, rt_uint8_t len, rt_uint8_t *data)
{
	
	if((rt_i2c_master_send(bus, RX8010_ADDR_7BIT, RT_I2C_WR, data, 4))>=0)
	{
		return RT_EOK;
	}
	else
	{
			return -RT_ERROR;
	}
}



static rt_device_t _i2c_find(const char *name)
{
    rt_device_t dev;
    dev = rt_device_find(name);
    if (!dev)
    {
        rt_kprintf("search device failed: %s\n", name);
        return RT_NULL;
    }

    if (rt_device_open(dev, RT_DEVICE_OFLAG_RDWR) != RT_EOK)
    {
        rt_kprintf("open device failed: %s\n", name);
        return RT_NULL;
    }
    return dev;
}

static int  init_all_registers(void)
{
  rt_uint8_t data[2];
	int err = 0;
	//set reserved register 0x17 with specified value of 0xD8
	data[0] = 0x17;
	data[1] = 0xD8;
	err = rx8010_write_reg((struct rt_i2c_bus_device *)i2c_dev, 2, data);
	if (err)
	{
		rt_kprintf("write 0x17 faild\n");
	  return -1;
	}
	
	data[0] = 0x30;
	data[1] = 0x00;
	err = rx8010_write_reg((struct rt_i2c_bus_device *)i2c_dev, 2, data);
	if (err)
	{
		rt_kprintf("write 0x30 faild\n");
	  return -1;
	}

	data[0] = 0x31;
	data[1] = 0x08;
	err = rx8010_write_reg((struct rt_i2c_bus_device *)i2c_dev, 2, data);
	if (err)
	{
		rt_kprintf("write 0x31 faild\n");
	 return -1;
	}	

	data[0] = 0x32;
	data[1] = 0x00;
	err = rx8010_write_reg((struct rt_i2c_bus_device *)i2c_dev, 2, data);
	if (err)
	{
		rt_kprintf("write RX8010_IRQ faild\n");
	  return -1;
	}	
	return 0;
}



static int get_timestamp(real_time_t* buffer) 
{	
	  static struct tm tm_new = {0};
    //static char buffer[80];
		rt_uint8_t buf[7];
		rt_uint8_t date[7];
		rt_uint8_t data[7];
		rt_uint8_t ctrl[2];
    int err;
    
		ctrl[0] = RX8010_FLAG;
		err = rx8010_read_reg((struct rt_i2c_bus_device *)i2c_dev,1,ctrl);
		if (err)
		{
			rt_kprintf("read RX8010_FLAG faild\n");
			return 0;
		}
    
		if (ctrl[0] & RX8010_FLAG_VLF) 
		{
			  //rt_kprintf("\r\n Frequency stop was detected,clear\r\n");
			  ctrl[0] &= ~(RX8010_FLAG_VLF | RX8010_FLAG_AF | RX8010_FLAG_TF | RX8010_FLAG_UF);
				data[0] = RX8010_FLAG;
				data[1] = ctrl[0];
				err = rx8010_write_reg((struct rt_i2c_bus_device *)i2c_dev, 2, data);
				if (err)
				{
					rt_kprintf("write RX8010_FLAG faild\n");
					return 0;
				}	
			 init_all_registers(); 
			 return 0;
		}

		date[0] = RX8010_SEC;
    err = rx8010_read_regs((struct rt_i2c_bus_device *)i2c_dev,7,date);
		if (err)
	  {
		  rt_kprintf("read RX8010_SEC faild\n");
	    return 0;
	  }
		memset(buf,0,7);
		rt_memcpy(buf,date,7);
		tm_new.tm_sec =  bcd2bin(buf[RX8010_SEC -  RX8010_SEC]   & 0x7f);
    tm_new.tm_min=   bcd2bin(buf[RX8010_MIN -  RX8010_SEC]   & 0x7f);
    tm_new.tm_hour = bcd2bin(buf[RX8010_HOUR - RX8010_SEC]  & 0x7f);
    tm_new.tm_mday = bcd2bin(buf[RX8010_MDAY - RX8010_SEC]  & 0x3f);
    tm_new.tm_mon =  bcd2bin(buf[RX8010_MONTH- RX8010_SEC] & 0x1f) - 1;
    tm_new.tm_year = bcd2bin(buf[RX8010_YEAR - RX8010_SEC]);
		if(tm_new.tm_year<70)
			tm_new.tm_year+=100;
		err = mktime(&tm_new);
		if( err == -1 )
		{
		     rt_kprintf("Error: unable to make time using mktime\n");
		}
		else
		{
				rt_memcpy(&g_fat_tm, &tm_new, sizeof(struct tm));
				g_fat_tm_valid = RT_TRUE;
				strftime(buffer->real_time, 40, "%b %d, %Y\n\n   %H:%M:%S\n\n       %a",&tm_new);//%Y-%m-%d %H:%M:%S"  
			  strftime(buffer->real_time_01, 40, "%Y-%m-%d %H:%M",&tm_new);
		  	strftime(buffer->time_for_data_record, 40, "%Y-%m-%d %H:%M:%S",&tm_new);
			  strftime(buffer->year_mon_day,9, "%Y%m%d",&tm_new);
			  strftime(buffer->year , 5, "%Y", &tm_new );
			  strftime(buffer->month ,3, "%m", &tm_new );  
			  strftime(buffer->day,   3, "%d", &tm_new );  
			  strftime(buffer->hour , 3, "%H", &tm_new ); 
			  strftime(buffer->min ,  3, "%M", &tm_new ); 
			  strftime(buffer->sec,   3, "%S", &tm_new ); 
			  strftime(buffer->week , 3, "%w", &tm_new ); 
        //rt_kprintf("%s",buffer);
		}
    return 1;	
}

static int set_timestamp(set_time_t* val)
{
	  rx8010_write_regs((struct rt_i2c_bus_device *)i2c_dev,4,val->data0);
	  rx8010_write_regs((struct rt_i2c_bus_device *)i2c_dev,4,val->data1);
    return RT_EOK;
}


static int set_rtc_ram(uint8_t* val)
{
	  rt_uint8_t buf[10];
    buf[0] = RX8010_RAM;
	  rt_memcpy(buf+1,val,2);
    //rt_size_t result;
	  rx8010_write_regs((struct rt_i2c_bus_device *)i2c_dev,3,buf);
    return RT_EOK;
}

static int get_rtc_ram(uint8_t* val)
{
	  int err;
	  rt_uint8_t date[2];
	  date[0] = RX8010_RAM;
    err = rx8010_read_regs((struct rt_i2c_bus_device *)i2c_dev,2,date);
		if (err)
	  {
		  rt_kprintf("read RX8010_SEC faild\n");
	    return 0;
	  }
	  val[0] = date[0];
		val[1] = date[1];
    return RT_EOK;
}


static rt_err_t rt1052_rx8010_rtc_init(rt_device_t dev)
{
	i2c_dev = _i2c_find("i2c1");
	rt_uint8_t data[2];
	rt_uint8_t ctrl[4];
	int need_clear = 0;
	rt_uint8_t err;
	if (i2c_dev == RT_NULL)
	{
			rt_kprintf("search i2c device faild\n");
			return -1;
	}
	else
	{
			rt_kprintf("i2c1 device ok\n");
	}

	init_all_registers(); 

	rt_memset(ctrl,0,1);
	ctrl[0] = RX8010_FLAG;
	err = rx8010_read_reg((struct rt_i2c_bus_device *)i2c_dev,1,ctrl);
	if (err)
	{
		rt_kprintf("read RX8010_FLAG faild\n");
		return -1;
	}
 
  
	if(ctrl[0] & RX8010_FLAG_VLF)
	{	
			rt_kprintf("\r\n Frequency stop was detected\r\n");
		  need_clear = 1;
	}
	
	if (ctrl[0] & RX8010_FLAG_AF) 
  {
		rt_kprintf("\r\n Alarm was detected\r\n");
			need_clear = 1;
	}

	if (ctrl[0] & RX8010_FLAG_TF)
			need_clear = 1;

	if (ctrl[0] & RX8010_FLAG_UF)
			need_clear = 1;

	if (need_clear) 
	{
		rt_kprintf("clear\n");
		ctrl[0] &= ~(RX8010_FLAG_VLF | RX8010_FLAG_AF | RX8010_FLAG_TF | RX8010_FLAG_UF);
		data[0] = RX8010_FLAG;
		data[1] = ctrl[0];
		err = rx8010_write_reg((struct rt_i2c_bus_device *)i2c_dev, 2, data);
		if (err)
		{
			rt_kprintf("write RX8010_FLAG faild\n");
			return -1;
		}	
	}
//	data[0] = 0x1f;
//	data[1] = 0x40;
//	err = rx8010_write_reg((struct rt_i2c_bus_device *)i2c_dev, 2, data);
//	if (err)
//	{
//		rt_kprintf("write 0x1f faild\n");
//	  return -1;
//	}	
//	set_timestamp(1661482089);
//	data[0] = 0x1f;
//	data[1] = 0x00;
//	err = rx8010_write_reg((struct rt_i2c_bus_device *)i2c_dev, 2, data);
//	if (err)
//	{
//		rt_kprintf("write 0x1f faild\n");
//	  return -1;
//	}	
	return RT_EOK; 	
}

static rt_err_t rt1052_rx8010_rtc_open(rt_device_t dev, rt_uint16_t oflag)
{
    return RT_EOK; 
}

static rt_err_t rt1052_rx8010_rtc_close(rt_device_t dev) 
{
    return RT_EOK; 
} 

static rt_size_t rt1052_rx8010_rtc_read(rt_device_t dev, rt_off_t pos, void* buffer, rt_size_t size)
{
    return 0; 
}

static rt_size_t rt1052_rx8010_rtc_write(rt_device_t dev, rt_off_t pos, const void* buffer, rt_size_t size)
{
    return 0; 
}

static rt_err_t rt1052_rx8010_rtc_control(rt_device_t dev, int cmd, void *args)
{
    RT_ASSERT(dev != RT_NULL);

    switch(cmd)
    {
        case RT_DEVICE_CTRL_RTC_GET_TIME: 
        {
             get_timestamp((real_time_t*)args); 
        }
        break;
            
        case RT_DEVICE_CTRL_RTC_SET_TIME: 
        {
            set_timestamp((set_time_t *)args); 
        }
        break;
        case RT_DEVICE_CTRL_RTC_SET_RAM:
				{
							set_rtc_ram((uint8_t*)args);
				}		
        case RT_DEVICE_CTRL_RTC_GET_RAM:
				{
							get_rtc_ram((uint8_t*)args);
				}					    
        default:
            return RT_EINVAL; 
    }

    return RT_EOK; 
}

static struct rt_device device = 
{
    .type    = RT_Device_Class_RTC, 
    .init    = rt1052_rx8010_rtc_init, 
    .open    = rt1052_rx8010_rtc_open, 
    .close   = rt1052_rx8010_rtc_close, 
    .read    = rt1052_rx8010_rtc_read,
    .write   = rt1052_rx8010_rtc_write,
    .control = rt1052_rx8010_rtc_control, 
};

int rt_hw_rx8010_rtc_init(void)
{
    rt_err_t ret = RT_EOK;
    ret = rt_device_register(&device, "rtc", RT_DEVICE_FLAG_RDWR); 
    if(ret != RT_EOK)
    {
        return ret; 
    }
    return RT_EOK; 
}
INIT_DEVICE_EXPORT(rt_hw_rx8010_rtc_init);

/* ----------------------------------------------------------------
 * FatFS timestamp provider.
 * Called by FatFS on f_write/f_close to stamp directory entries.
 * Reads from the global cache that get_timestamp() refreshes every
 * 100 ms in the i2c1 task loop.
 *
 * FAT timestamp encoding (DWORD):
 *   bits 31..25  year - 1980
 *   bits 24..21  month (1..12)
 *   bits 20..16  day   (1..31)
 *   bits 15..11  hour  (0..23)
 *   bits 10.. 5  min   (0..59)
 *   bits  4.. 0  sec/2 (0..29)
 * -------------------------------------------------------------- */
DWORD get_fattime(void)
{
    if (!g_fat_tm_valid)
        return 0;

    return ((DWORD)(g_fat_tm.tm_year + 1900 - 1980) << 25)
         | ((DWORD)(g_fat_tm.tm_mon + 1)             << 21)
         | ((DWORD) g_fat_tm.tm_mday                 << 16)
         | ((DWORD) g_fat_tm.tm_hour                 << 11)
         | ((DWORD) g_fat_tm.tm_min                  <<  5)
         | ((DWORD)(g_fat_tm.tm_sec / 2)                    );
}

#endif /*RT_USING_RTC */




