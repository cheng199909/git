#include "drv_touch_ft5206.h"
#include "drv_touch.h"
#include "string.h"
#include "drv_pin.h"
#include "fsl_iomuxc.h"
#include "fsl_gpio.h"


static struct touch_driver ft5206_driver; 


//触摸中断使能 
static void ft5206_isr_enable(rt_bool_t enable)
{
    if(enable == RT_TRUE)
    {
        rt_pin_irq_enable(TP_FT_INT, PIN_IRQ_ENABLE);
    }
    else
    {
        rt_pin_irq_enable(TP_FT_INT, PIN_IRQ_DISABLE);
    }
} 
 


static void ft5206_touch_isr(void *parameter)
{ 
    ft5206_isr_enable(RT_FALSE);
		rt_sem_release(ft5206_driver.isr_sem); 
}


#if 0
static void ft5206_hw_reset()
{
		gpio_pin_config_t rst_int_config = {kGPIO_DigitalOutput, 0, kGPIO_NoIntmode};
		rt_kprintf("ft5206 hw reset\n");
		/* RST和INT引脚 */
		IOMUXC_SetPinMux(TOUCH_PAD_RST_IOMUXC, 0U);                                   
		IOMUXC_SetPinMux(TOUCH_PAD_INT_IOMUXC, 0U);
    
		 /* RST和INT引脚 */
		IOMUXC_SetPinConfig(TOUCH_PAD_RST_IOMUXC, GTP_RST_INT_PAD_CONFIG_DATA); 
		IOMUXC_SetPinConfig(TOUCH_PAD_INT_IOMUXC, GTP_RST_INT_PAD_CONFIG_DATA);
	  /* 先把RST INT配置为输出模式 */
	  /* 初始化 RST INT 引脚 */
		GPIO_PinInit(TOUCH_PAD_RST_GPIO, TOUCH_PAD_RST_GPIO_PIN, &rst_int_config);
		GPIO_PinInit(TOUCH_PAD_INT_GPIO, TOUCH_PAD_INT_GPIO_PIN, &rst_int_config);
   
		/*
		1.RST、INT低电平
		2.至少延时100us
		3.RST切换为高电平
		4.至少延时5ms
		5.INT切换为浮空输入*/
		/*复位为低电平，为初始化做准备*/
		GPIO_PinWrite(TOUCH_PAD_INT_GPIO, TOUCH_PAD_INT_GPIO_PIN, 0U);
		GPIO_PinWrite(TOUCH_PAD_RST_GPIO, TOUCH_PAD_RST_GPIO_PIN, 0U);
		rt_thread_mdelay(RT_TICK_PER_SECOND / 20);
		/*拉高一段时间，进行初始化*/
		GPIO_PinWrite(TOUCH_PAD_RST_GPIO, TOUCH_PAD_RST_GPIO_PIN, 1U);
		rt_thread_mdelay(RT_TICK_PER_SECOND / 20);
//		//INT配置成中断输入
//		rst_int_config.direction = kGPIO_DigitalInput;
//		rst_int_config.outputLogic = 0;
//		rst_int_config.interruptMode = kGPIO_IntRisingEdge;
//		GPIO_PinInit(TOUCH_PAD_INT_GPIO, TOUCH_PAD_INT_GPIO_PIN, &rst_int_config);
//		/* 使能引脚中断 */  

//		GPIO_PortEnableInterrupts(TOUCH_PAD_INT_GPIO, 1U << TOUCH_PAD_INT_GPIO_PIN);
}
#endif

static void ft5206_init(struct rt_i2c_bus_device *i2c_bus)
{
	  #if 1
    ft5206_driver.isr_sem = rt_sem_create("ft5206", 0, RT_IPC_FLAG_FIFO);
    RT_ASSERT(ft5206_driver.isr_sem);
    rt_sem_release(ft5206_driver.isr_sem);
	  rt_pin_attach_irq(TP_FT_INT, PIN_IRQ_MODE_FALLING, ft5206_touch_isr, &ft5206_driver);//PIN_IRQ_MODE_FALLING  PIN_IRQ_MODE_RISING
    rt_pin_irq_enable(TP_FT_INT, PIN_IRQ_ENABLE);
	  rt_thread_mdelay(RT_TICK_PER_SECOND / 5);
	  rt_kprintf("ft5206_init done \n");
		#endif 
}
 

static void ft5206_deinit(void)
{
    rt_sem_delete(ft5206_driver.isr_sem);
}


static rt_bool_t ft5206_probe(struct rt_i2c_bus_device *i2c_bus)
{
	  uint8_t temp[2]; 
	  uint8_t buff[2];
		//ft5206_hw_reset();
	  temp[0]=FT_DEVIDE_MODE;
	  temp[1]=0;
		//rt_kprintf("touch write FT_DEVICE_MODE\n");
	  if(rt_touch_write(FT5206_ADDR,temp,2)==0)	      //进入正常操作模式 
	  {
				rt_kprintf("FT5206 enter normal mode ok\n");
		}
	  temp[0]=FT_ID_G_MODE;
	  temp[1]=0;
	  rt_touch_write(FT5206_ADDR,temp,2);		//查询模式 
   								
	  temp[0]=FT_ID_G_THGROUP;
	  temp[1]=22;                          //触摸有效值，22，越小越灵敏	
	  rt_touch_write(FT5206_ADDR,temp,2);	 //设置触摸有效值
	
	  temp[0]=FT_ID_G_PERIODACTIVE;
	  temp[1]=12;                          //激活周期，不能小于12，最大14  
		rt_touch_write(FT5206_ADDR,temp,2); 
  	
		//读取版本号，参考值：0x3003
	  temp[0]= FT_ID_G_LIB_VERSION;
 		rt_touch_read(FT5206_ADDR,temp,1,buff,2);
		//rt_kprintf("VER: %#x %#x\r\n", buff[0],buff[1]);
		if((buff[0]==0X30&&buff[1]==0X03)||buff[1]==0X01||buff[1]==0X02)//�汾:0X3003/0X0001/0X0002
	  {
		  rt_kprintf("CTP ID:%x\r\n",((uint16_t)buff[0]<<8)+buff[1]);
			return RT_TRUE;
	  }  
    else
    {
        //rt_kprintf("[TP] Uknow chip device: %#x %#x\r\n", buffer[0],buffer[1]);
    }
    return RT_TRUE;
}



const uint16_t FT5206_TPX_TBL[5]={FT_TP1_REG,FT_TP2_REG,FT_TP3_REG,FT_TP4_REG,FT_TP5_REG};
//扫描触摸屏(采用查询方式)
//mode:0,正常扫描.
//返回值:当前触屏状态.
//0,触屏无触摸;1,触屏有触摸
static rt_err_t ft5206_read_point(touch_message_t msg)
{
	  uint8_t touch_status = 0;
		static rt_uint8_t s_tp_down = 0;
		rt_uint8_t cmd[2];
		uint8_t buf[4];
		
	  if(rt_sem_take(ft5206_driver.isr_sem,RT_WAITING_FOREVER)==RT_EOK)
		{
			   cmd[0] = (rt_uint8_t)(FT_REG_NUM_FINGER );
				 rt_touch_read(FT5206_ADDR,cmd,1, &touch_status,1);//读取触摸点的状态 
			   //rt_kprintf("touch_status:%d\n",touch_status);
				 if(touch_status == 0)
				 {
						if(s_tp_down)
						{
								s_tp_down = 0;
								msg->event = TOUCH_EVENT_UP;
						}
						else
						{
								msg->event = TOUCH_EVENT_NONE;
						}
						ft5206_isr_enable(RT_TRUE);
						return RT_EOK;
				 }
				else
				{
								cmd[0] = FT_TP1_REG;
								rt_touch_read(FT5206_ADDR,cmd,1,buf,4);	//读取XY坐标值
								msg->x =  480-(((uint16_t)(buf[0]&0X0F)<<8)+buf[1]);  //TOUCH1_XH只有低4位，
								msg->y =  480-(((uint16_t)(buf[2]&0X0F)<<8)+buf[3]);   //TOUCH1_YH只有低4位，
								if(s_tp_down)
								{
										msg->event = TOUCH_EVENT_MOVE;
								}
								else
								{
										msg->event = TOUCH_EVENT_DOWN;
										s_tp_down = 1;
								}
								ft5206_isr_enable(RT_TRUE);
								return RT_EOK;
				}
		}
    else
		{
			  ft5206_isr_enable(RT_TRUE);
				return RT_ERROR;
		}
    
}



struct touch_ops ft5206_ops =
{
    .init       = ft5206_init,
    .deinit     = ft5206_deinit,
    .read_point = ft5206_read_point,
};

static int ft5206_driver_register(void)
{
    ft5206_driver.probe     = ft5206_probe;
    ft5206_driver.ops       = &ft5206_ops;
    ft5206_driver.user_data = RT_NULL;
    rt_touch_drivers_register(&ft5206_driver);
    return RT_EOK;
}
INIT_DEVICE_EXPORT(ft5206_driver_register);
