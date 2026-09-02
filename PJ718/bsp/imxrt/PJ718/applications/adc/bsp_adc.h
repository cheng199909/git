#ifndef __BSP_ADC_H
#define __BSP_ADC_H
#include <rthw.h>
#include <rtthread.h>
#include "pad_config.h"
#include "fsl_common.h"
#include "fsl_adc.h"

/*********************************************************
 * ADC GPIO端口、引脚号及IOMUXC复用宏定义
 *  引脚功能       引脚标号      
 *  ADC1_IN3-----GPIO_AD_B0_14      流量传感器电压采集引脚
 *********************************************************/

#define FLOWRATE_ADC_GPIO               GPIO1
#define FLOWRATE_ADC_GPIO_PIN           (14U)
#define FLOWRATE_ADC_IOMUXC             IOMUXC_GPIO_AD_B0_14_GPIO1_IO14



/*定义使用的ADC*/ 
#define ADCx                            ADC1
#define FLOWRATE_ADC_CHANNEL_GROUP      0U  //ADC1 通道组，最多只能使用8个通道组（0到7）
#define ADC_FLOWRATE_CHANNEL            3U  //ADC1 通道宏定义
 

/*********************************************************
 * ADC引脚PAD配置
 ****************************************************************/
#define ADC_PAD_CONFIG_DATA            (SRE_0_SLOW_SLEW_RATE|\
                                        DSE_6_R0_6|\
                                        SPEED_2_MEDIUM_100MHz|\
                                        ODE_0_OPEN_DRAIN_DISABLED|\
                                        PKE_0_PULL_KEEPER_DISABLED|\
                                        PUE_0_KEEPER_SELECTED|\
                                        PUS_0_100K_OHM_PULL_DOWN|\
                                        HYS_0_HYSTERESIS_DISABLED)   
																				/* 配置说明 : */
																				/* 转换速率: 转换速率慢
																					驱动强度: R0/6 
																					带宽配置 : medium(100MHz)
																					开漏配置: 关闭 
																					拉/保持器配置: 关闭
																					拉/保持器选择: 保持器（上面已关闭，配置无效）
																					上拉/下拉选择: 100K欧姆下拉（上面已关闭，配置无效）
																					滞回器配置: 关闭 */ 

 
float get_bar(void);
rt_bool_t get_sensor_ready_sta(void);
void set_sensor_ready_sta(rt_bool_t sta);
#endif /* __BSP_ADC_H */



















