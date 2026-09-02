#ifndef __DRV_TOUCH_FT5206_H
#define __DRV_TOUCH_FT5206_H	
#include "fsl_common.h"
#include "pad_config.h"
#include "drv_pin.h"

//与电容触摸屏连接的芯片引脚(未包含IIC引脚) 
//IO操作函数	  
#define TP_FT_INT             GET_PIN(2,26)        /* GPIO_B1_10 */
#define TP_FT_RST             GET_PIN(3,26)        /* GPIO_EMC_40 */

#define TP_PRES_DOWN          0x80     //触屏被按下	  
#define TP_CATH_PRES          0x40     //有按键按下了 
#define CT_MAX_TOUCH          10       //电容屏支持的点数,固定为5点

//I2C读写命令	
#define FT5206_ADDR           0x70      //FT5206 地址
#define FT_CMD_WR 				    0X70    	//写命令
#define FT_CMD_RD 				    0X71		  //读命令
  
//FT5206 部分寄存器定义 
#define FT_DEVIDE_MODE 			  0x00      //FT5206模式控制寄存器
#define FT_REG_NUM_FINGER     0x02		  //触摸状态寄存器

#define FT_TP1_REG 				    0X03	  	//第一个触摸点数据地址
#define FT_TP2_REG 				    0X09		  //第二个触摸点数据地址
#define FT_TP3_REG 				    0X0F		  //第三个触摸点数据地址
#define FT_TP4_REG 				    0X15		  //第四个触摸点数据地址
#define FT_TP5_REG 				    0X1B		  //第五个触摸点数据地址  
 

#define	FT_ID_G_LIB_VERSION		0xA1		  //版本		
#define FT_ID_G_MODE 			    0xA4   		//FT5206中断模式控制寄存器
#define FT_ID_G_THGROUP			  0x80   		//触摸有效值设置寄存器
#define FT_ID_G_PERIODACTIVE	0x88   		//激活状态周期设置寄存器

/*定义触摸芯片的复位引脚*/
#define TOUCH_PAD_RST_GPIO 	      GPIO3
#define TOUCH_PAD_RST_GPIO_PIN 	  (26U)
#define TOUCH_PAD_RST_IOMUXC	    IOMUXC_GPIO_EMC_40_GPIO3_IO26

/*定义芯片的中断输出引脚*/
#define TOUCH_PAD_INT_GPIO 	      GPIO2
#define TOUCH_PAD_INT_GPIO_PIN 	  (26U)
#define TOUCH_PAD_INT_IOMUXC	    IOMUXC_GPIO_B1_10_GPIO2_IO26

#define GTP_RST_INT_PAD_CONFIG_DATA     (SRE_0_SLOW_SLEW_RATE| \
																				DSE_6_R0_6| \
																				SPEED_1_MEDIUM_100MHz| \
																				ODE_0_OPEN_DRAIN_DISABLED| \
																				PKE_1_PULL_KEEPER_ENABLED| \
																				PUE_0_KEEPER_SELECTED| \
																				PUS_2_100K_OHM_PULL_UP| \
																				HYS_0_HYSTERESIS_DISABLED)   
    /* 配置说明 : */
    /* 转换速率: 转换速率慢
        驱动强度: R0/6 
        带宽配置 : medium(100MHz)
        开漏配置: 关闭 
        拉/保持器配置: 使能
        拉/保持器选择: 保持器
        上拉/下拉选择: 100K欧姆上拉(选择了保持器此配置无效)
        滞回器配置: 禁止 */ 
				
				
uint8_t FT5206_WR_Reg(uint16_t reg,uint8_t *buf,uint8_t len);
void FT5206_RD_Reg(uint16_t reg,uint8_t *buf,uint8_t len);
uint8_t FT5206_Init(void);
uint8_t FT5206_Scan(uint8_t mode);

#endif

















