#ifndef _MCP3425_H
#define _MCP3425_H

 


#ifndef MCP3425_I2CBUS_NAME
#define MCP3425_I2CBUS_NAME          "i2c1"  /* 连接的I2C总线设备名称 */
#endif
 
#define MCP3425_ADDR_7BIT             0xD0  //从设备芯片地址
#define MCP3425_START_CONVERSION_ONCE 0x88 


//信号增益--PGA bit 1-0
#define PGAX1   0x00
#define PGAX2   0x01
#define PGAX4   0x02
#define PGAX8   0x03

//采样速率      bit 3-2
#define SPS240  0x00 //12位
#define SPS60   0x04 //14位
#define SPS15   0x08 //16位

//转换模式      bit 4
#define SIGLE_MODE      0x00   //单次转换模式 
#define CONTINUOUS_MODE 0x10   //连续转换模式


//初始化配置
#define INIT_CONFIG   (PGAX1|SPS15|SIGLE_MODE)

//启动单次转换 
#define START_A_SINGLE_CONVERT  0x80 


float get_cur_temp(void);
#endif 
