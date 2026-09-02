#include <rtthread.h>
#include <rtdevice.h>
#include "drv_bmp_280.h"
#include "public.h"
#include <stdio.h>
#include "fsl_common.h" 

 /* ��������ز��� */
static struct rt_i2c_bus_device *bmp280_i2c_bus = RT_NULL;
#define BMP280_I2CBUS_NAME          "i2c3"  /* ���ӵ�I2C�����豸���� */

cal_para_t cal_data;
BMP280_S32_t fine_temp;

 /* BMP280д���� */
rt_err_t bmp280_write(struct rt_i2c_bus_device *bus,rt_uint8_t reg_addr, rt_uint8_t *data, rt_uint32_t data_len)
{
	  rt_size_t result;
	  rt_uint8_t buf[10];
	  rt_memset(buf,0,10);
    buf[0] = reg_addr;
	  rt_memcpy(buf+1,data,data_len);
    if(bus!=RT_NULL) 
		{
				result = rt_i2c_master_send(bus, OPS_WIRTE, RT_I2C_NO_STOP, buf, data_len+1);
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


 /* bmp280������ */
rt_err_t bmp280_read(struct rt_i2c_bus_device *bus,rt_uint8_t reg_addr, rt_uint8_t *buf, rt_uint32_t len)
{
	     rt_err_t res = RT_ERROR;
	     if(bus!=RT_NULL) 
		   {
					rt_i2c_master_send(bus, OPS_WIRTE, RT_I2C_NO_STOP, &reg_addr,1);
					//��ȡ�������ݴ���buf
					if(len == rt_i2c_master_recv(bus, OPS_READ, RT_I2C_RD, buf, len))//��ַ������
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
 


/*bmp280��λ*/
void bmp280_reset(struct rt_i2c_bus_device *i2c_bus)
{
	  rt_uint8_t data = RESET_VAL;
	  bmp280_write(i2c_bus,CHIP_RESET_REG,&data,1);
}


/*��ȡID*/
void bmp280_read_id(struct rt_i2c_bus_device *i2c_bus,uint8_t* chip_id)
{
	  bmp280_read(i2c_bus,CHIP_ID_REG,chip_id,1);
	  //rt_kprintf("chip_id:%#x\r\n",*chip_id);
}


/*���ù���ģʽ����ѹ���¶Ȳ����ʣ��˲�������������*/
void bmp280_config(struct rt_i2c_bus_device *i2c_bus)
{
	  rt_uint8_t data[2] = {0x5D,0x88};
	  bmp280_write(i2c_bus,CTRL_MEAS_REG,&data[0],1);    //osrs_t[2:0]:010 ,osrs_p[2:0]:111, mode: 01
	  bmp280_write(i2c_bus,CHIP_CONFIG_REG,&data[1],1);  //t_sb:100,  filter:010, spi_en:0
}


/*��ȡ״̬��Ϣ*/
rt_bool_t bmp280_get_status(struct rt_i2c_bus_device *i2c_bus,uint8_t *chip_status)
{
	  bmp280_read(i2c_bus,CHIP_STATUS_REG,chip_status,1);
		if(*chip_status==0x00)
		{
				return RT_TRUE;
		}
		else
		{
				return RT_FALSE;
		}
}



/*��ȡ��ѹ���ݺ��¶�����*/
void read_temperature_pressure(struct rt_i2c_bus_device *i2c_bus,BMP280_S32_t *buff_raw_data)
{
	  //uint8_t i = 0;
	  uint8_t buff[6]={0};
			bmp280_config(i2c_bus);
		rt_thread_mdelay(50);
		/*������ȡ6���ֽ�*/
		bmp280_read(i2c_bus,PRESS_MSB_REG,buff,6);

		buff_raw_data[0] =     buff[0] << 12 | buff[1] << 4 | buff[2] >> 4;   //raw_pressure_val
		buff_raw_data[1] =     buff[3] << 12 | buff[4] << 4 | buff[5] >> 4;   //raw_temp_val
		
}


/*��ȡ����У׼��������*/
void read_cal(struct rt_i2c_bus_device *i2c_bus,cal_para_t *cal_data)
{
	  //uint8_t i = 0;
	  uint8_t buff[26]={0};
	  /*������ȡ26��У׼�ֽ�*/
		bmp280_read(i2c_bus,CALIB_START_REG,buff,24); 
//		rt_kprintf("cal data\r\n" );
//		for(i=0;i<24;i++)
//		{
//				rt_kprintf("%#x\n",buff[i]);
//		}
	  /*��ÿ�����ֽ�У׼�������Ϊһ����*/	
		cal_data->dig_T1 =  (buff[1]<<8)|buff[0];
		cal_data->dig_T2 =  (buff[3]<<8)|buff[2];
		cal_data->dig_T3 =  (buff[5]<<8)|buff[4];
		cal_data->dig_P1 =  (buff[7]<<8)|buff[6];
		cal_data->dig_P2 =  (buff[9]<<8)|buff[8];
		cal_data->dig_P3 =  (buff[11]<<8)|buff[10];
		cal_data->dig_P4 =  (buff[13]<<8)|buff[12];
		cal_data->dig_P5 =  (buff[15]<<8)|buff[14];
		cal_data->dig_P6 =  (buff[17]<<8)|buff[16];
		cal_data->dig_P7 =  (buff[19]<<8)|buff[18];
		cal_data->dig_P8 =  (buff[21]<<8)|buff[20];
		cal_data->dig_P9 =  (buff[23]<<8)|buff[22];
		
}


/**
 * Compensation algorithm is taken from BMP280 datasheet.
 *
 * Return value is in degrees Celsius.
 */
BMP280_S32_t compensate_temperature(cal_para_t *cal_data,BMP280_S32_t *buff_raw_data) 
{
	  BMP280_S32_t var1, var2;
		var1 = (((buff_raw_data[1] >> 3) - ((cal_data->dig_T1 << 1)))* cal_data->dig_T2) >> 11;
		var2 = (((((buff_raw_data[1] >> 4) - cal_data->dig_T1)* ((buff_raw_data[1] >> 4) - cal_data->dig_T1)) >> 12)* cal_data->dig_T3) >> 14;
		fine_temp = var1 + var2;
	  return (fine_temp * 5 + 128) >> 8;
}


/**
 * Compensation algorithm is taken from BMP280 datasheet.
 *
 * Return value is in Pa, 24 integer bits and 8 fractional bits.
 */
BMP280_S64_t compensate_pressure(cal_para_t *cal_data,BMP280_S32_t *buff_raw_data) 
{
	BMP280_S64_t var1, var2, p;
	
	var1 = fine_temp - 128000;
	var2 = var1 * var1 * cal_data->dig_P6;
	var2 = var2 + ((var1 * cal_data->dig_P5) << 17);
	var2 = var2 + (((BMP280_S64_t)cal_data->dig_P4) << 35);
	var1 = ((var1 * var1 * cal_data->dig_P3) >> 8) + ((var1 * cal_data->dig_P2) << 12);
	var1 = (((BMP280_S64_t) 1 << 47) + var1) * (cal_data->dig_P1) >> 33;
	if (var1 == 0) 
	{
		return 0;  // avoid exception caused by division by zero
	}
	p = 1048576 - buff_raw_data[0];
	p = (((p << 31) - var2) * 3125) / var1;
	var1 = (cal_data->dig_P9 * (p >> 13) * (p >> 13)) >> 25;
	var2 = (cal_data->dig_P8 * p) >> 19;
	p = ((p + var1 + var2) >> 8) + (cal_data->dig_P7 << 4);
	return p;
}


/*��ȡѹ�����¶����ݲ�����*/
void Get_True_Pressure_Temp(BMP280_TypeDef_t* data)
{
	   BMP280_S32_t temp = 0;
	   BMP280_S64_t pressure = 0;
	   BMP280_S32_t buff_raw_data[3];
		 read_temperature_pressure(bmp280_i2c_bus,buff_raw_data);    
	   temp = compensate_temperature( &cal_data, buff_raw_data);
	   pressure = compensate_pressure( &cal_data, buff_raw_data);
	   data->true_temp = (float)temp/100;
     data->true_pressure_Pa = 	(float)pressure/256.0f;
	   data->true_pressure_bar =  data->true_pressure_Pa/100000.0f;
	   data->true_pressure_mar = data->true_pressure_Pa/100.0f;
	   data->true_pressure_hPa = data->true_pressure_mar;
	   data->true_pressure_KPa =  data->true_pressure_Pa/1000.0f;
//	   rt_kprintf("atm.:%.2f Kpa\n",data->true_pressure_KPa);
//	   rt_kprintf("true_temp.:%.2f ^C\n",data->true_temp);
	   return;
}

/*bmp280��ʼ��*/
rt_bool_t bmp280_init(struct rt_i2c_bus_device *i2c_bus)
{
	  uint8_t chip_id=0; 
		bmp280_read_id(bmp280_i2c_bus,&chip_id);

	  if(chip_id == CHIP_DEFAULT_ID)
		{
			  rt_kprintf("chip_id:%#x\r\n",chip_id);
				read_cal(bmp280_i2c_bus,&cal_data);
			  rt_thread_mdelay(1);
			  bmp280_reset(bmp280_i2c_bus);
			  rt_thread_mdelay(10);
			  bmp280_config(bmp280_i2c_bus);
			  rt_thread_mdelay(50); 
			  return RT_EOK;
		}
		else
		{
			rt_kprintf("**********chip id:%#x*****************\n",chip_id);
		}
		return RT_FALSE;
}

static rt_err_t rt1052_bmp280_init(rt_device_t dev)
{
	   rt_err_t res = RT_ERROR;
		 bmp280_i2c_bus = rt_i2c_bus_device_find(BMP280_I2CBUS_NAME);
		 if(bmp280_i2c_bus!=RT_NULL) 
		 {
				 rt_kprintf("bmp280 set i2c bus to %s\r\n", BMP280_I2CBUS_NAME);
				 res = RT_EOK; 
		 }
		 else
		 {
					rt_kprintf("bmp280 i2c bus not found\r\n");
					return res;
		 }
     if(bmp280_init(bmp280_i2c_bus)==RT_EOK)
		 {
					rt_kprintf("bmp280 init OK!\r\n");
		 }
		 else
		 {
					res = RT_ERROR;
		      rt_kprintf("bmp280 init error!\r\n");
		 }
	   return res; 	
}

static rt_err_t rt1052_bmp280_open(rt_device_t dev, rt_uint16_t oflag)
{
    return RT_EOK; 
}

static rt_err_t rt1052_bmp280_close(rt_device_t dev) 
{
    return RT_EOK; 
} 

static rt_size_t rt1052_bmp280_read(rt_device_t dev, rt_off_t pos, void* buffer, rt_size_t size)
{
    return 0; 
}

static rt_size_t rt1052_bmp280_write(rt_device_t dev, rt_off_t pos, const void* buffer, rt_size_t size)
{
    return 0; 
}



static rt_err_t rt1052_bmp280_control(rt_device_t dev, int cmd, void *args)
{
    RT_ASSERT(dev != RT_NULL);
    switch(cmd)
    {
        case RT_DEVICE_CTRL_BMP280_GET_DATA:
        {
             Get_True_Pressure_Temp((BMP280_TypeDef_t*)args);
             return RT_EOK;
        }
        default:return RT_EINVAL;
    }
}

static struct rt_device device = 
{
    .type    = RT_Device_Class_Sensor, 
    .init    = rt1052_bmp280_init, 
    .open    = rt1052_bmp280_open, 
    .close   = rt1052_bmp280_close, 
    .read    = rt1052_bmp280_read,
    .write   = rt1052_bmp280_write,
    .control = rt1052_bmp280_control, 
};

int rt_hw_bmp280_init(void)
{
    rt_err_t ret = RT_EOK;
    ret = rt_device_register(&device, "bmp280", RT_DEVICE_FLAG_RDWR); 
    if(ret != RT_EOK)
    {
        return ret; 
    }
    return RT_EOK; 
}
INIT_DEVICE_EXPORT(rt_hw_bmp280_init); 
