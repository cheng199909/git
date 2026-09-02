#ifndef _DRV_MCP3421_PIPE_PRESSURE_H
#define _DRV_MCP3421_PIPE_PRESSURE_H


//器件地址
#define MCP3421_I2C_ADDRESS           0xD0

//信号增益--PGA bit 1-0
#define PGAX1   0x00   //1 V/V
#define PGAX2   0x01   //2 V/V
#define PGAX4   0x02   //4 V/V
#define PGAX8   0x03   //8 V/V


//采样速率      bit 3-2
#define SPS240  0x00 //12位
#define SPS60   0x01 //14位
#define SPS15   0x02 //16位
#define SPS3R75 0x03 //18位


//转换模式      bit 4
#define SIGLE_MODE      0x0   //单次转换模式 
#define CONTINUOUS_MODE 0x1   //连续转换模式


//初始化配置
#define INIT_CONFIG   (PGAX8|SPS3R75<<2|SIGLE_MODE<<4)

//启动单次转换 
#define START_A_SINGLE_CONVERT  0x80 

#endif
