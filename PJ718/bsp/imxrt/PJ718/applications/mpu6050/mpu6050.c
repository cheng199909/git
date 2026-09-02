#include "mpu6050.h"
#include <math.h>
//不用
#if 0

#define MPU6050_DEBUG  0

static uint8_t _motioin_status;


uint8_t get_motioin_status(void)
{
		return _motioin_status;
}


//获取设备运动状态
void _get_motioin_status(float data0,float data1,float data2)
{
	  static float picth=0.0f;
	  static float roll=0.0f;
	  static float yaw=0.0f;
	  static float delta_picth;
	  static float delta_roll;
	  static float delta_yaw;
	  //获取差值
	  delta_picth = fabs(data0) - picth;
		delta_roll =  fabs(data1) - roll;
		delta_yaw =   fabs(data2) - yaw;
	  #if MPU6050_DEBUG
		rt_kprintf("pitch: %.4f\n",delta_picth);
		rt_kprintf("roll:  %.4f\n",delta_roll);
		rt_kprintf("yaw:   %.4f\n",delta_yaw);
		rt_kprintf("\n\n");
	  #endif
	  //将当前读数保存为上一次读数
		if(picth!=fabs(data0))
		{
				picth = fabs(data0);
		}

	  if(roll!=fabs(data1))
		{
				roll	= fabs(data1);
		}

    if(yaw!=fabs(data2))
		{
				yaw  = fabs(data2);
		}
    
		//如果读数超过5，表明设备正在使用中
		if((fabs(delta_picth) >5.0f) || (fabs(delta_roll)>5.0f) || (fabs(delta_yaw)>5.0f))
		{
			  #if MPU6050_DEBUG
			  rt_kprintf("DEV_MOVING\n");
			  #endif
				_motioin_status = DEV_MOVING;
		}
		else
		{
			  #if MPU6050_DEBUG
			   rt_kprintf("DEV_STATIC\n");
			  #endif
				_motioin_status =  DEV_STATIC;
		}
}




ALIGN(RT_ALIGN_SIZE)
static char thread_mpu6050_entry_stack[2048];
static struct rt_thread thread_mpu6050;
static void thread_mpu6050_entry(void *parameter)
{
		static float data[3];
    struct rt_device *mpu6050_device;
	  mpu6050_device = rt_device_find("mpu6050");
	    
	  if(RT_NULL != mpu6050_device)
	  {
			  rt_kprintf("mpu6050 device found!\n");
			  mpu6050_device->init(mpu6050_device);
	  }
		else
		{
				 rt_kprintf("mpu6050  device not found!\n");
		}
		
    while (1)
    {
				//pitch:俯仰角 精度:0.1°   范围:-90.0° <---> +90.0°
				//roll:横滚角  精度:0.1°   范围:-180.0°<---> +180.0°
				//yaw:航向角   精度:0.1°   范围:-180.0°<---> +180.0°
				mpu6050_device->control(mpu6050_device,RT_DEVICE_CTRL_MPU_GET_DATA, (float*)data);
				#if MPU6050_DEBUG
				rt_kprintf("-pitch: %.4f\n",data[0]);
				rt_kprintf("-roll:  %.4f\n",data[1]);
				rt_kprintf("-yaw:   %.4f\n",data[2]);
				rt_kprintf("\n\n");
				#endif
				_get_motioin_status(data[0],data[1],data[2]);
				rt_thread_mdelay(200);
    }
}

void mpu6050_task(void)
{
		rt_thread_init(&thread_mpu6050,
									 "mpu6050",
									 thread_mpu6050_entry,
									 RT_NULL,
									 &thread_mpu6050_entry_stack[0],
									 sizeof(thread_mpu6050_entry_stack),2,100);
    rt_thread_startup(&thread_mpu6050);
}
#endif