#include <rtthread.h>
#include <rthw.h>
#include "board.h"
#include "fsl_gpio.h"
#include "fsl_iomuxc.h"
#include "bsp_nvic.h"
#include "public.h"
#include "bsp_adc.h" 

static struct rt_adc_device  adc1_dev;
volatile bool ADC1_ConversionDoneFlag;
volatile uint32_t ADC1_ConvertedValue;


/**
* @brief  初始化ADC相关IOMUXC的MUX复用配置
* @param  无
* @retval 无
*/
static void ADC_IOMUXC_MUX_Config(void)
{
  IOMUXC_SetPinMux(FLOWRATE_ADC_IOMUXC, 0U);  	
}
/**
* @brief  初始化ADC相关IOMUXC的MUX复用配置
* @param  无
* @retval 无
*/
static void ADC_IOMUXC_PAD_Config(void)
{
   IOMUXC_SetPinConfig(FLOWRATE_ADC_IOMUXC, ADC_PAD_CONFIG_DATA);     
}

 /**
  * @brief  初始化ADC相关的GPIO模式
  * @param  无
  * @retval 无
  */
static void ADC_IO_Mode_Config(void)
{
    /* 定义gpio初始化配置结构体 */
  gpio_pin_config_t adc_config; 
   /*ADC，GPIO配置*/   
  adc_config.direction = kGPIO_DigitalInput;  //输入模式
  //adc_config.outputLogic =  1;              //默认高电平，在输入模式下配置该选项无效
  adc_config.interruptMode = kGPIO_NoIntmode; //不使用中断
	GPIO_PinInit(FLOWRATE_ADC_GPIO, FLOWRATE_ADC_GPIO_PIN, &adc_config);
}



/**
  * @brief  初始化控制ADC的IO
  * @param  无
  * @retval 无
  */
void ADC_pin_init(void)
{
  ADC_IOMUXC_MUX_Config();//设置引脚功能
  ADC_IOMUXC_PAD_Config();//设置引脚配置参数，驱动强度、转换速率等
  ADC_IO_Mode_Config();   //设置引脚模式，输入/输出，是否开启中断等
	Set_NVIC_PriorityGroup(Group_4); 
}


 /**
  * @brief  初始化ADC工作模式
  * @param  无
  * @retval 无
  */
static void ADC_Mode_Config(ADC_Type *base, rt_uint32_t channel)
{
  adc_config_t adcConfigStrcut;                   //定义ADC 模式配置结构体
  /*初始化ADC工作模式*/
  adc_channel_config_t adcChannelConfigStruct;    //ADC 通道配置结构体
  ADC_GetDefaultConfig(&adcConfigStrcut);         //获取ADC 默认工作模式
  adcConfigStrcut.resolution = kADC_Resolution12Bit;
	if(base == ADC1)
	{
		  ADC_pin_init(); 
			ADC_Init(ADC1, &adcConfigStrcut);               //配置ADC工作模式
		  /*设置ADC的硬件求平均值*/
      ADC_SetHardwareAverageConfig(ADC1, kADC_HardwareAverageCount32);
		  /*ADC转换通道设置*/
			adcChannelConfigStruct.channelNumber = channel;//设置ADC转换通道对应的外部输入通道
			adcChannelConfigStruct.enableInterruptOnConversionCompleted = true; //使能转换完成中断
			ADC_SetChannelConfig(ADC1, FLOWRATE_ADC_CHANNEL_GROUP, &adcChannelConfigStruct);
		  /*进行硬件校准*/
			if (kStatus_Success == ADC_DoAutoCalibration(ADC1))
			{
				 rt_kprintf("ADC1 calculated!\r\n");
			}
			else
			{
				 rt_kprintf("calculating ADC1 failed!\r\n");
			}
			/*设置中断优先级,*/
			set_IRQn_Priority(ADC1_IRQn,Group4_PreemptPriority_3, Group4_SubPriority_0);
	}
}



/*ADC1中断服务函数*/
void ADC1_IRQHandler(void)
{
	rt_interrupt_enter();
  /*设置ADC转换完成标志*/
  ADC1_ConversionDoneFlag = true;
  /*读取转换结果，读取之后硬件自动清除转换完成中断标志位*/
  ADC1_ConvertedValue = ADC_GetChannelConversionValue(ADC1, FLOWRATE_ADC_CHANNEL_GROUP);
	rt_interrupt_leave();
}



rt_err_t imxrt_adc_enable(struct rt_adc_device *device, rt_uint32_t channel, rt_bool_t enabled)
{
		if(device !=RT_NULL && device == &adc1_dev)
		{
				if(enabled == RT_TRUE)
				{
					  ADC_Mode_Config(ADC1,channel); //初始化ADC1工作模式，并且进行硬件校准。
						/*开启中断*/
            EnableIRQ(ADC1_IRQn); 
					  rt_kprintf("adc1 enabled\n");
				}
				if(enabled == RT_FALSE)
				{
						/*关闭中断*/
            DisableIRQ(ADC1_IRQn);
				}
		}
		return 0;
}


rt_err_t imxrt_adc_convert(struct rt_adc_device *device, rt_uint32_t channel, rt_uint32_t *value)
{
	  adc_channel_config_t adcChannelConfigStruct; 
		if(device !=RT_NULL && device == &adc1_dev)
		{
				if(channel == ADC_FLOWRATE_CHANNEL)
				{
						adcChannelConfigStruct.channelNumber = ADC_FLOWRATE_CHANNEL;
						adcChannelConfigStruct.enableInterruptOnConversionCompleted = true;
		        ADC_SetChannelConfig(ADC1, FLOWRATE_ADC_CHANNEL_GROUP, &adcChannelConfigStruct);
					  if(ADC1_ConversionDoneFlag)
						{
								ADC1_ConversionDoneFlag = false;
							  *value = ADC1_ConvertedValue; 
						}
				}
		}
		return 0;
}



const static struct rt_adc_ops imxrt_adc_ops =
{
    .enabled  = imxrt_adc_enable,
    .convert =  imxrt_adc_convert,
};




int rt_hw_adc_init(void)
{
    int ret = RT_EOK;
    ret = rt_hw_adc_register(&adc1_dev,"adc1", &imxrt_adc_ops, RT_NULL);
    return ret;
}
INIT_BOARD_EXPORT(rt_hw_adc_init);



