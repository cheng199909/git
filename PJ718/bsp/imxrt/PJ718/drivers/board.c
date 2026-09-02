/*
 * Copyright (c) 2006-2018, RT-Thread Development Team
 *
 * SPDX-License-Identifier: Apache-2.0
 *
 * Change Logs:
 * Date           Author       Notes
 * 2009-01-05     Bernard      first implementation
 */

#include <stdint.h>
#include <rthw.h>
#include <rtthread.h>
#include "board.h"
#include "drv_uart.h"
#include "./delay/core_delay.h"  
#include "./i2c/bsp_i2c.h"
#include "inv_mpu.h"
#include "drv_mpu_6050.h"

extern void lcd_init(void);
extern  void DEMO_InitLcd(void);


// 定义编译信息结构
typedef struct {
    const char date[12];    // __DATE__ 格式: "Mmm dd yyyy"
    const char time[9];     // __TIME__ 格式: "hh:mm:ss"
    const char datetime[20]; // 完整日期时间
} compile_info_t;

// 编译时信息
const compile_info_t g_compile_info = {
    .date = __DATE__,
    .time = __TIME__,
    .datetime = __DATE__ " " __TIME__
};

// 获取编译时间字符串
const char* get_compile_time(void) 
{
    return g_compile_info.datetime;
}



#if defined(RT_USING_SDRAM) && defined(RT_USING_MEMHEAP_AS_HEAP)
struct rt_memheap system_heap;
#endif
 

/* SYS PLL configuration for RUN mode */
const clock_sys_pll_config_t sysPllConfig = { .loopDivider = 1U };

/* USB1 PLL configuration for RUN mode */
const clock_usb_pll_config_t usb1PllConfig = { .loopDivider = 0U};

/*******************************************************************************
 * Variables for BOARD_BootClockRUN configuration
 ******************************************************************************/
const clock_arm_pll_config_t armPllConfig_BOARD_BootClockRUN = {
    .loopDivider = 44, /* PLL loop divider, Fout = Fin * 44 = 528Mhz */
};

const clock_sys_pll_config_t sysPllConfig_BOARD_BootClockRUN = {
    .loopDivider = 1, /* PLL loop divider, Fout = Fin * ( 20 + loopDivider*2 + numerator / denominator ) */
    .numerator   = 0, /* 30 bit numerator of fractional loop divider */
    .denominator = 1, /* 30 bit denominator of fractional loop divider */
    .src         = 0, /* Bypass clock source, 0 - OSC 24M, 1 - CLK1_P and CLK1_N */
};

const clock_usb_pll_config_t usb1PllConfig_BOARD_BootClockRUN = {
    .loopDivider = 0, /* PLL loop divider, Fout = Fin * 20 */
};

#if 0
static void BOARD_BootClockGate(void)
{
    /* Disable all unused peripheral clock */
    CCM->CCGR0 = 0x78001860U;
    CCM->CCGR1 = 0x0F0C0000U;
    CCM->CCGR2 = 0x1E1F8078U;
    CCM->CCGR3 = 0x78079E7FU;
    CCM->CCGR4 = 0x00000000U;
    CCM->CCGR5 = 0x7F81861FU;
    CCM->CCGR6 = 0x60007FE6U;
}
#endif

void Board_PinInit(void)
{
	  /*********RGB Init**********/
	  /* GPIO */
    CLOCK_EnableClock(kCLOCK_Iomuxc);
    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_04_LCD_DATA00, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_04_LCD_DATA00, 0x01B0B0U); /* LCD_B3 */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_05_LCD_DATA01, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_05_LCD_DATA01, 0x01B0B0U); /* LCD_B4 */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_06_LCD_DATA02, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_06_LCD_DATA02, 0x01B0B0U); /* LCD_B5 */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_07_LCD_DATA03, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_07_LCD_DATA03, 0x01B0B0U); /* LCD_B6 */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_08_LCD_DATA04, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_08_LCD_DATA04, 0x01B0B0U); /* LCD_B7 */

    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_09_LCD_DATA05, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_09_LCD_DATA05, 0x01B0B0U); /* LCD_G2 */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_10_LCD_DATA06, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_10_LCD_DATA06, 0x01B0B0U); /* LCD_G3 */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_11_LCD_DATA07, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_11_LCD_DATA07, 0x01B0B0U); /* LCD_G4 */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_12_LCD_DATA08, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_12_LCD_DATA08, 0x01B0B0U); /* LCD_G5 */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_13_LCD_DATA09, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_13_LCD_DATA09, 0x01B0B0U); /* LCD_G6 */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_14_LCD_DATA10, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_14_LCD_DATA10, 0x01B0B0U); /* LCD_G7 */

    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_15_LCD_DATA11, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_15_LCD_DATA11, 0x01B0B0U); /* LCD_R3 */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B1_00_LCD_DATA12, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B1_00_LCD_DATA12, 0x01B0B0U); /* LCD_R4 */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B1_01_LCD_DATA13, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B1_01_LCD_DATA13, 0x01B0B0U); /* LCD_R5 */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B1_02_LCD_DATA14, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B1_02_LCD_DATA14, 0x01B0B0U); /* LCD_R6 */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B1_03_LCD_DATA15, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B1_03_LCD_DATA15, 0x01B0B0U); /* LCD_R7 */

    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_00_LCD_CLK,    0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_00_LCD_CLK,    0x01B0B0u); /* LCD_CLK */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_02_LCD_HSYNC,  0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_02_LCD_HSYNC,  0x01B0B0u); /* LCD_HSYNC */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_03_LCD_VSYNC,  0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_03_LCD_VSYNC,  0x01B0B0u); /* LCD_VSYNC */
    IOMUXC_SetPinMux(IOMUXC_GPIO_B0_01_LCD_ENABLE, 0U);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_01_LCD_ENABLE, 0x01B0B0u); /* LCD_ENABLE */   
		

		/****************uart pin init****************/

    #ifdef BSP_USING_LPUART1

        IOMUXC_SetPinMux(
            IOMUXC_GPIO_AD_B0_12_LPUART1_TX,        /* GPIO_AD_B0_12 is configured as LPUART1_TX */
            0U);                                    /* Software Input On Field: Input Path is determined by functionality */
        IOMUXC_SetPinMux(
            IOMUXC_GPIO_AD_B0_13_LPUART1_RX,        /* GPIO_AD_B0_13 is configured as LPUART1_RX */
            0U);                                    /* Software Input On Field: Input Path is determined by functionality */
        IOMUXC_SetPinConfig(
            IOMUXC_GPIO_AD_B0_12_LPUART1_TX,        /* GPIO_AD_B0_12 PAD functional properties : */
            0x10B0u);                               /* Slew Rate Field: Slow Slew Rate
                                                     Drive Strength Field: R0/6
                                                     Speed Field: medium(100MHz)
                                                     Open Drain Enable Field: Open Drain Disabled
                                                     Pull / Keep Enable Field: Pull/Keeper Enabled
                                                     Pull / Keep Select Field: Keeper
                                                     Pull Up / Down Config. Field: 100K Ohm Pull Down
                                                     Hyst. Enable Field: Hysteresis Disabled */
        IOMUXC_SetPinConfig(
            IOMUXC_GPIO_AD_B0_13_LPUART1_RX,        /* GPIO_AD_B0_13 PAD functional properties : */
            0x10B0u);                               /* Slew Rate Field: Slow Slew Rate
                                                     Drive Strength Field: R0/6
                                                     Speed Field: medium(100MHz)
                                                     Open Drain Enable Field: Open Drain Disabled
                                                     Pull / Keep Enable Field: Pull/Keeper Enabled
                                                     Pull / Keep Select Field: Keeper
                                                     Pull Up / Down Config. Field: 100K Ohm Pull Down
                                                     Hyst. Enable Field: Hysteresis Disabled */
				#endif
				#ifdef BSP_USING_LPUART2
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_AD_B1_02_LPUART2_TX,
										0U);
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_AD_B1_03_LPUART2_RX,
										0U);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_AD_B1_02_LPUART2_TX,
										0x10B0u);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_AD_B1_03_LPUART2_RX,
										0x10B0u);
				#endif
				#ifdef BSP_USING_LPUART3
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_AD_B1_06_LPUART3_TX,
										0U);
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_AD_B1_07_LPUART3_RX,
										0U);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_AD_B1_06_LPUART3_TX,
										0x10B0u);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_AD_B1_07_LPUART3_RX,
										0x10B0u);
				#endif
				#ifdef BSP_USING_LPUART4
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_B1_00_LPUART4_TX,
										0U);
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_B1_01_LPUART4_RX,
										0U);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_B1_00_LPUART4_TX,
										0x10B0u);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_B1_01_LPUART4_RX,
										0x10B0u);
				#endif
				#ifdef BSP_USING_LPUART5
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_B1_12_LPUART5_TX,
										0U);
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_B1_13_LPUART5_RX,
										0U);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_B1_12_LPUART5_TX,
										0x10B0u);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_B1_13_LPUART5_RX,
										0x10B0u);
				#endif
				#ifdef BSP_USING_LPUART6
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_AD_B0_02_LPUART6_TX,
										0U);
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_AD_B0_03_LPUART6_RX,
										0U);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_AD_B0_02_LPUART6_TX,
										0x10B0u);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_AD_B0_03_LPUART6_RX,
										0x10B0u);
				#endif
				#ifdef BSP_USING_LPUART7
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_EMC_31_LPUART7_TX,
										0U);
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_EMC_32_LPUART7_RX,
										0U);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_EMC_31_LPUART7_TX,
										0x10B0u);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_EMC_32_LPUART7_RX,
										0x10B0u);
				#endif
				#ifdef BSP_USING_LPUART8
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_AD_B1_10_LPUART8_TX,
										0U);
								IOMUXC_SetPinMux(
										IOMUXC_GPIO_AD_B1_11_LPUART8_RX,
										0U);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_AD_B1_10_LPUART8_TX,
										0x10B0u);
								IOMUXC_SetPinConfig(
										IOMUXC_GPIO_AD_B1_11_LPUART8_RX,
										0x10B0u);
				#endif		
}


//fs_sd.c文件调用
void BOARD_SD_Pin_Config(uint32_t speed, uint32_t strength)
{
	  /*********SD pin Init**********/
		IOMUXC_SetPinMux(
	  	IOMUXC_GPIO_B1_12_GPIO2_IO28,           /* GPIO_B1_12 is configured as GPIO2_IO28 */
		  0U);                                    /* Software Input On Field: Input Path is determined by functionality */

		IOMUXC_SetPinMux(
				IOMUXC_GPIO_SD_B0_00_USDHC1_CMD,        /* GPIO_SD_B0_00 is configured as USDHC1_CMD */
				0U);                                    /* Software Input On Field: Input Path is determined by functionality */
		IOMUXC_SetPinMux(
				IOMUXC_GPIO_SD_B0_01_USDHC1_CLK,        /* GPIO_SD_B0_01 is configured as USDHC1_CLK */
				0U);                                    /* Software Input On Field: Input Path is determined by functionality */
		IOMUXC_SetPinMux(
				IOMUXC_GPIO_SD_B0_02_USDHC1_DATA0,      /* GPIO_SD_B0_02 is configured as USDHC1_DATA0 */
				0U);                                    /* Software Input On Field: Input Path is determined by functionality */
		IOMUXC_SetPinMux(
				IOMUXC_GPIO_SD_B0_03_USDHC1_DATA1,      /* GPIO_SD_B0_03 is configured as USDHC1_DATA1 */
				0U);                                    /* Software Input On Field: Input Path is determined by functionality */
		IOMUXC_SetPinMux(
				IOMUXC_GPIO_SD_B0_04_USDHC1_DATA2,      /* GPIO_SD_B0_04 is configured as USDHC1_DATA2 */
				0U);                                    /* Software Input On Field: Input Path is determined by functionality */
		IOMUXC_SetPinMux(
				IOMUXC_GPIO_SD_B0_05_USDHC1_DATA3,      /* GPIO_SD_B0_05 is configured as USDHC1_DATA3 */
				0U);    
				
		IOMUXC_SetPinConfig(
				IOMUXC_GPIO_B1_12_GPIO2_IO28,           /* GPIO_B1_12 PAD functional properties : */
				0x017089u);                             /* Slew Rate Field: Fast Slew Rate
																									 Drive Strength Field: R0(150 Ohm @ 3.3V, 260 Ohm@1.8V)
																									 Speed Field: medium(100MHz)
																									 Open Drain Enable Field: Open Drain Disabled
																									 Pull / Keep Enable Field: Pull/Keeper Enabled
																									 Pull / Keep Select Field: Pull
																									 Pull Up / Down Config. Field: 47K Ohm Pull Up
																									 Hyst. Enable Field: Hysteresis Enabled */

		IOMUXC_SetPinConfig(
				IOMUXC_GPIO_SD_B0_00_USDHC1_CMD,        /* GPIO_SD_B0_00 PAD functional properties : */
				0x017089u);                             /* Slew Rate Field: Fast Slew Rate
																									 Drive Strength Field: R0(150 Ohm @ 3.3V, 260 Ohm@1.8V)
																									 Speed Field: medium(100MHz)
																									 Open Drain Enable Field: Open Drain Disabled
																									 Pull / Keep Enable Field: Pull/Keeper Enabled
																									 Pull / Keep Select Field: Pull
																									 Pull Up / Down Config. Field: 47K Ohm Pull Up
																									 Hyst. Enable Field: Hysteresis Enabled */
		IOMUXC_SetPinConfig(
				IOMUXC_GPIO_SD_B0_01_USDHC1_CLK,        /* GPIO_SD_B0_01 PAD functional properties : */
				0x014089u);                             /* Slew Rate Field: Fast Slew Rate
																									 Drive Strength Field: R0(150 Ohm @ 3.3V, 260 Ohm@1.8V)
																									 Speed Field: medium(100MHz)
																									 Open Drain Enable Field: Open Drain Disabled
																									 Pull / Keep Enable Field: Pull/Keeper Disabled
																									 Pull / Keep Select Field: Keeper
																									 Pull Up / Down Config. Field: 47K Ohm Pull Up
																									 Hyst. Enable Field: Hysteresis Enabled */
		IOMUXC_SetPinConfig(
				IOMUXC_GPIO_SD_B0_02_USDHC1_DATA0,      /* GPIO_SD_B0_02 PAD functional properties : */
				0x017089u);                             /* Slew Rate Field: Fast Slew Rate
																									 Drive Strength Field: R0(150 Ohm @ 3.3V, 260 Ohm@1.8V)
																									 Speed Field: medium(100MHz)
																									 Open Drain Enable Field: Open Drain Disabled
																									 Pull / Keep Enable Field: Pull/Keeper Enabled
																									 Pull / Keep Select Field: Pull
																									 Pull Up / Down Config. Field: 47K Ohm Pull Up
																									 Hyst. Enable Field: Hysteresis Enabled */
		IOMUXC_SetPinConfig(
				IOMUXC_GPIO_SD_B0_03_USDHC1_DATA1,      /* GPIO_SD_B0_03 PAD functional properties : */
				0x017089u);                             /* Slew Rate Field: Fast Slew Rate
																									 Drive Strength Field: R0(150 Ohm @ 3.3V, 260 Ohm@1.8V)
																									 Speed Field: medium(100MHz)
																									 Open Drain Enable Field: Open Drain Disabled
																									 Pull / Keep Enable Field: Pull/Keeper Enabled
																									 Pull / Keep Select Field: Pull
																									 Pull Up / Down Config. Field: 47K Ohm Pull Up
																									 Hyst. Enable Field: Hysteresis Enabled */
		IOMUXC_SetPinConfig(
				IOMUXC_GPIO_SD_B0_04_USDHC1_DATA2,      /* GPIO_SD_B0_04 PAD functional properties : */
				0x017089u);                             /* Slew Rate Field: Fast Slew Rate
																									 Drive Strength Field: R0(150 Ohm @ 3.3V, 260 Ohm@1.8V)
																									 Speed Field: medium(100MHz)
																									 Open Drain Enable Field: Open Drain Disabled
																									 Pull / Keep Enable Field: Pull/Keeper Enabled
																									 Pull / Keep Select Field: Pull
																									 Pull Up / Down Config. Field: 47K Ohm Pull Up
																									 Hyst. Enable Field: Hysteresis Enabled */
		IOMUXC_SetPinConfig(
				IOMUXC_GPIO_SD_B0_05_USDHC1_DATA3,      /* GPIO_SD_B0_05 PAD functional properties : */
				0x017089u);                             /* Slew Rate Field: Fast Slew Rate
																									 Drive Strength Field: R0(150 Ohm @ 3.3V, 260 Ohm@1.8V)
																									 Speed Field: medium(100MHz)
																									 Open Drain Enable Field: Open Drain Disabled
																									 Pull / Keep Enable Field: Pull/Keeper Enabled
																									 Pull / Keep Select Field: Pull
																									 Pull Up / Down Config. Field: 47K Ohm Pull Up
																									 Hyst. Enable Field: Hysteresis Enabled */			
		
	  
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B0_00_USDHC1_CMD,
                        IOMUXC_SW_PAD_CTL_PAD_SPEED(speed) | IOMUXC_SW_PAD_CTL_PAD_SRE_MASK |
                            IOMUXC_SW_PAD_CTL_PAD_PKE_MASK | IOMUXC_SW_PAD_CTL_PAD_PUE_MASK |
                            IOMUXC_SW_PAD_CTL_PAD_HYS_MASK | IOMUXC_SW_PAD_CTL_PAD_PUS(1) |
                            IOMUXC_SW_PAD_CTL_PAD_DSE(strength));
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B0_01_USDHC1_CLK,
                        IOMUXC_SW_PAD_CTL_PAD_SPEED(speed) | IOMUXC_SW_PAD_CTL_PAD_SRE_MASK |
                            IOMUXC_SW_PAD_CTL_PAD_HYS_MASK | IOMUXC_SW_PAD_CTL_PAD_PUS(0) |
                            IOMUXC_SW_PAD_CTL_PAD_DSE(strength));
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B0_02_USDHC1_DATA0,
                        IOMUXC_SW_PAD_CTL_PAD_SPEED(speed) | IOMUXC_SW_PAD_CTL_PAD_SRE_MASK |
                            IOMUXC_SW_PAD_CTL_PAD_PKE_MASK | IOMUXC_SW_PAD_CTL_PAD_PUE_MASK |
                            IOMUXC_SW_PAD_CTL_PAD_HYS_MASK | IOMUXC_SW_PAD_CTL_PAD_PUS(1) |
                            IOMUXC_SW_PAD_CTL_PAD_DSE(strength));
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B0_03_USDHC1_DATA1,
                        IOMUXC_SW_PAD_CTL_PAD_SPEED(speed) | IOMUXC_SW_PAD_CTL_PAD_SRE_MASK |
                            IOMUXC_SW_PAD_CTL_PAD_PKE_MASK | IOMUXC_SW_PAD_CTL_PAD_PUE_MASK |
                            IOMUXC_SW_PAD_CTL_PAD_HYS_MASK | IOMUXC_SW_PAD_CTL_PAD_PUS(1) |
                            IOMUXC_SW_PAD_CTL_PAD_DSE(strength));
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B0_04_USDHC1_DATA2,
                        IOMUXC_SW_PAD_CTL_PAD_SPEED(speed) | IOMUXC_SW_PAD_CTL_PAD_SRE_MASK |
                            IOMUXC_SW_PAD_CTL_PAD_PKE_MASK | IOMUXC_SW_PAD_CTL_PAD_PUE_MASK |
                            IOMUXC_SW_PAD_CTL_PAD_HYS_MASK | IOMUXC_SW_PAD_CTL_PAD_PUS(1) |
                            IOMUXC_SW_PAD_CTL_PAD_DSE(strength));
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B0_05_USDHC1_DATA3,
                        IOMUXC_SW_PAD_CTL_PAD_SPEED(speed) | IOMUXC_SW_PAD_CTL_PAD_SRE_MASK |
                            IOMUXC_SW_PAD_CTL_PAD_PKE_MASK | IOMUXC_SW_PAD_CTL_PAD_PUE_MASK |
                            IOMUXC_SW_PAD_CTL_PAD_HYS_MASK | IOMUXC_SW_PAD_CTL_PAD_PUS(1) |
                            IOMUXC_SW_PAD_CTL_PAD_DSE(strength));

}


/*******************************************************************************
 * Code for BOARD_BootClockRUN configuration
 ******************************************************************************/
void BOARD_BootClockRUN(void)
{
    /* Init RTC OSC clock frequency. */
    CLOCK_SetRtcXtalFreq(32768U);
    /* Set XTAL 24MHz clock frequency. */
    CLOCK_SetXtalFreq(24000000U);
    /* Setting PeriphClk2Mux and PeriphMux to provide stable clock before PLLs are initialed */
    CLOCK_SetMux(kCLOCK_PeriphClk2Mux, 1); /* Set PERIPH_CLK2 MUX to OSC */
    CLOCK_SetMux(kCLOCK_PeriphMux, 1);     /* Set PERIPH_CLK MUX to PERIPH_CLK2 */
    /* Setting the VDD_SOC to 1.5V. It is necessary to config AHB to 600Mhz. */
    DCDC->REG3 = (DCDC->REG3 & (~DCDC_REG3_TRG_MASK)) | DCDC_REG3_TRG(0x12);
    /* Waiting for DCDC_STS_DC_OK bit is asserted */
    while (DCDC_REG0_STS_DC_OK_MASK != (DCDC_REG0_STS_DC_OK_MASK & DCDC->REG0))
    {
    }
    /* Init ARM PLL. */
    CLOCK_InitArmPll(&armPllConfig_BOARD_BootClockRUN);
    /* Init System PLL. */
#ifndef SKIP_SYSCLK_INIT
    CLOCK_InitSysPll(&sysPllConfig_BOARD_BootClockRUN);
#endif
    /* Init Usb1 PLL. */
#if !(defined(XIP_EXTERNAL_FLASH) && (XIP_EXTERNAL_FLASH == 1))
    CLOCK_InitUsb1Pll(&usb1PllConfig_BOARD_BootClockRUN);
#endif
    /* Enbale Video PLL output. */
    CCM_ANALOG->PLL_VIDEO |= CCM_ANALOG_PLL_VIDEO_ENABLE_MASK;
    /* Set periph clock2 clock source. */
    CLOCK_SetMux(kCLOCK_PeriphClk2Mux, 0);
    /* Set PERIPH_CLK2_PODF. */
    CLOCK_SetDiv(kCLOCK_PeriphClk2Div, 0);
    /* Set periph clock source. */
    CLOCK_SetMux(kCLOCK_PeriphMux, 0);
    /* Set AHB_PODF. */
    CLOCK_SetDiv(kCLOCK_AhbDiv, 0);
    /* Set IPG_PODF. */
    CLOCK_SetDiv(kCLOCK_IpgDiv, 3);
    /* Set ARM_PODF. */
    CLOCK_SetDiv(kCLOCK_ArmDiv, 0);
    /* Set preperiph clock source. */
    CLOCK_SetMux(kCLOCK_PrePeriphMux, 3);
    /* Set PERCLK_PODF. */
    CLOCK_SetDiv(kCLOCK_PerclkDiv, 1);
    /* Set per clock source. */
    CLOCK_SetMux(kCLOCK_PerclkMux, 0);
    /* Set Usdhc1 clock source. */
    CLOCK_SetMux(kCLOCK_Usdhc1Mux, 0);
    /* Set USDHC1_PODF. */
    CLOCK_SetDiv(kCLOCK_Usdhc1Div, 1);

#ifndef SKIP_SYSCLK_INIT
    /* Set Semc alt clock source. */
    CLOCK_SetMux(kCLOCK_SemcAltMux, 0);
    /* Set Semc clock source. */
    CLOCK_SetMux(kCLOCK_SemcMux, 1);
    /* Set SEMC_PODF. */
    CLOCK_SetDiv(kCLOCK_SemcDiv, 1);
#endif
    /* Set Flexspi clock source. */
    CLOCK_SetMux(kCLOCK_FlexspiMux, 0);
    /* Set FLEXSPI_PODF. */
    CLOCK_SetDiv(kCLOCK_FlexspiDiv, 1);

    /* Set Uart clock source. */
    CLOCK_SetMux(kCLOCK_UartMux, 0);
    /* Set UART_CLK_PODF. */
    CLOCK_SetDiv(kCLOCK_UartDiv, 0);
    /* Set Lcdif pre clock source. */
    CLOCK_SetMux(kCLOCK_LcdifPreMux, 5);
    /* Set LCDIF_PRED. */
    CLOCK_SetDiv(kCLOCK_LcdifPreDiv, 1);
    /* Set LCDIF_CLK_PODF. */
    CLOCK_SetDiv(kCLOCK_LcdifDiv, 3);
    
    /* Set Flexio1 clock source. */
    CLOCK_SetMux(kCLOCK_Flexio1Mux, 3);
    /* Set FLEXIO1_CLK_PRED. */
    CLOCK_SetDiv(kCLOCK_Flexio1PreDiv, 1);
    /* Set FLEXIO1_CLK_PODF. */
    CLOCK_SetDiv(kCLOCK_Flexio1Div, 7);
    
    /* Set Pll3 sw clock source. */
    CLOCK_SetMux(kCLOCK_Pll3SwMux, 0);
//    /* Set lvds1 clock source. */
//    CCM_ANALOG->MISC1 =(CCM_ANALOG->MISC1 & (~CCM_ANALOG_MISC1_LVDS1_CLK_SEL_MASK)) | CCM_ANALOG_MISC1_LVDS1_CLK_SEL(0);
//    /* Set Lpi2c clock source. */
//    CLOCK_SetMux(kCLOCK_Lpi2cMux, 0);
//    /* Set LPI2C_CLK_PODF. */
//    CLOCK_SetDiv(kCLOCK_Lpi2cDiv, 0);
//    /* Set Usdhc2 clock source. */
//    CLOCK_SetMux(kCLOCK_Usdhc2Mux, 0);
//    /* Set USDHC2_PODF. */
//    CLOCK_SetDiv(kCLOCK_Usdhc2Div, 1);
//    /* Set Can clock source. */
//    CLOCK_SetMux(kCLOCK_CanMux, 2);
//    /* Set CAN_CLK_PODF. */
//    CLOCK_SetDiv(kCLOCK_CanDiv, 1);
//    /* Set Spdif clock source. */
//    CLOCK_SetMux(kCLOCK_SpdifMux, 3);
//    /* Set SPDIF0_CLK_PRED. */
//    CLOCK_SetDiv(kCLOCK_Spdif0PreDiv, 1);
//    /* Set SPDIF0_CLK_PODF. */
//    CLOCK_SetDiv(kCLOCK_Spdif0Div, 7);		
    /* Set Flexio2 clock source. */
//    CLOCK_SetMux(kCLOCK_Flexio2Mux, 3);
//    /* Set FLEXIO2_CLK_PRED. */
//    CLOCK_SetDiv(kCLOCK_Flexio2PreDiv, 1);
//    /* Set FLEXIO2_CLK_PODF. */
//    CLOCK_SetDiv(kCLOCK_Flexio2Div, 7);
//    /* Set Csi clock source. */
//    CLOCK_SetMux(kCLOCK_CsiMux, 0);
//    /* Set CSI_PODF. */
//    CLOCK_SetDiv(kCLOCK_CsiDiv, 1);
    /* Set Lpspi clock source. */
    CLOCK_SetMux(kCLOCK_LpspiMux, 2);
    /* Set LPSPI_PODF. */
    CLOCK_SetDiv(kCLOCK_LpspiDiv, 4);
//    /* Set Trace clock source. */
//    CLOCK_SetMux(kCLOCK_TraceMux, 2);
//    /* Set TRACE_PODF. */
//    CLOCK_SetDiv(kCLOCK_TraceDiv, 2);
//    /* Set Sai1 clock source. */
//    CLOCK_SetMux(kCLOCK_Sai1Mux, 0);
//    /* Set SAI1_CLK_PRED. */
//    CLOCK_SetDiv(kCLOCK_Sai1PreDiv, 3);
//    /* Set SAI1_CLK_PODF. */
//    CLOCK_SetDiv(kCLOCK_Sai1Div, 1);
//    /* Set Sai2 clock source. */
//    CLOCK_SetMux(kCLOCK_Sai2Mux, 0);
//    /* Set SAI2_CLK_PRED. */
//    CLOCK_SetDiv(kCLOCK_Sai2PreDiv, 3);
//    /* Set SAI2_CLK_PODF. */
//    CLOCK_SetDiv(kCLOCK_Sai2Div, 1);
//    /* Set Sai3 clock source. */
//    CLOCK_SetMux(kCLOCK_Sai3Mux, 0);
//    /* Set SAI3_CLK_PRED. */
//    CLOCK_SetDiv(kCLOCK_Sai3PreDiv, 3);
//    /* Set SAI3_CLK_PODF. */
//    CLOCK_SetDiv(kCLOCK_Sai3Div, 1); 
      /* Enbale Audio PLL output. */
//    CCM_ANALOG->PLL_AUDIO |= CCM_ANALOG_PLL_AUDIO_ENABLE_MASK;
	    /* Enable ENET PLL output. */
//    CCM_ANALOG->PLL_ENET |= CCM_ANALOG_PLL_ENET_ENABLE_MASK;
//    CCM_ANALOG->PLL_ENET |= CCM_ANALOG_PLL_ENET_ENET_25M_REF_EN_MASK;
    
		/* Update core clock */
    SystemCoreClockUpdate();
}
/* MPU configuration. */
static void BOARD_ConfigMPU(void)
{
    /* Disable I cache and D cache */
    SCB_DisableICache();
    SCB_DisableDCache();

    /* Disable MPU */
    ARM_MPU_Disable();

    /* Region 0 setting */
    MPU->RBAR = ARM_MPU_RBAR(0, 0xC0000000U);
    MPU->RASR = ARM_MPU_RASR(0, ARM_MPU_AP_FULL, 2, 0, 0, 0, 0, ARM_MPU_REGION_SIZE_512MB);

    /* Region 1 setting */
    MPU->RBAR = ARM_MPU_RBAR(1, 0x80000000U);
    MPU->RASR = ARM_MPU_RASR(0, ARM_MPU_AP_FULL, 2, 0, 0, 0, 0, ARM_MPU_REGION_SIZE_1GB);

    /* Region 2 setting */
    // spi flash: normal type, cacheable, no bufferable, no shareable
    MPU->RBAR = ARM_MPU_RBAR(2, 0x60000000U);
    MPU->RASR = ARM_MPU_RASR(0, ARM_MPU_AP_FULL, 0, 0, 1, 0, 0, ARM_MPU_REGION_SIZE_512MB);

    /* Region 3 setting */
    MPU->RBAR = ARM_MPU_RBAR(3, 0x00000000U);
    MPU->RASR = ARM_MPU_RASR(0, ARM_MPU_AP_FULL, 2, 0, 0, 0, 0, ARM_MPU_REGION_SIZE_1GB);

    /* Region 4 setting */
    MPU->RBAR = ARM_MPU_RBAR(4, 0x00000000U);
    MPU->RASR = ARM_MPU_RASR(0, ARM_MPU_AP_FULL, 0, 0, 1, 1, 0, ARM_MPU_REGION_SIZE_128KB);

    /* Region 5 setting */
    MPU->RBAR = ARM_MPU_RBAR(5, 0x20000000U);
    MPU->RASR = ARM_MPU_RASR(0, ARM_MPU_AP_FULL, 0, 0, 1, 1, 0, ARM_MPU_REGION_SIZE_128KB);

    /* Region 6 setting */
    MPU->RBAR = ARM_MPU_RBAR(6, 0x20200000U);
    MPU->RASR = ARM_MPU_RASR(0, ARM_MPU_AP_FULL, 0, 0, 1, 1, 0, ARM_MPU_REGION_SIZE_256KB);

#if defined(SDRAM_MPU_INIT)
    /* Region 7 setting */

	#if defined(RT_USING_SDRAM_16M)
    MPU->RBAR = ARM_MPU_RBAR(7, 0x80000000U);
    MPU->RASR = ARM_MPU_RASR(0, ARM_MPU_AP_FULL, 0, 0, 1, 1, 0, ARM_MPU_REGION_SIZE_16MB);

    /* Region 8 setting */
    //MPU->RBAR = ARM_MPU_RBAR(8, 0x81000000U);//
		MPU->RBAR = ARM_MPU_RBAR(8, 0x80800000U);
    MPU->RASR = ARM_MPU_RASR(0, ARM_MPU_AP_FULL, 1, 1, 0, 0, 0, ARM_MPU_REGION_SIZE_8MB);
	#else
    MPU->RBAR = ARM_MPU_RBAR(7, 0x80000000U);
    MPU->RASR = ARM_MPU_RASR(0, ARM_MPU_AP_FULL, 0, 0, 1, 1, 0, ARM_MPU_REGION_SIZE_32MB);

    /* Region 8 setting */
		MPU->RBAR = ARM_MPU_RBAR(8, 0x81E00000);
    MPU->RASR = ARM_MPU_RASR(0, ARM_MPU_AP_FULL, 1, 1, 0, 0, 0, ARM_MPU_REGION_SIZE_2MB);	
	#endif	
		
#endif

    /* Enable MPU */
    ARM_MPU_Enable(MPU_CTRL_PRIVDEFENA_Msk);

    /* Enable I cache and D cache */
    SCB_EnableDCache();
    SCB_EnableICache();
}

static void BOARD_USDHCClockConfiguration(void)
{
    CLOCK_InitSysPll(&sysPllConfig_BOARD_BootClockRUN);
    /*configure system pll PFD0 fractional divider to 24, output clock is 528MHZ * 18 / 24 = 396 MHZ*/
    CLOCK_InitSysPfd(kCLOCK_Pfd0, 24U);
    /* Configure USDHC clock source and divider */
    CLOCK_SetDiv(kCLOCK_Usdhc1Div, 0U);
    CLOCK_SetMux(kCLOCK_Usdhc1Mux, 1U);
	  NVIC_SetPriority(BOARD_SD_HOST_IRQ, 5U);
}



extern void vApplicationTickHook(void);
/**
 * This is the timer interrupt service routine.
 */
void SysTick_Handler(void)
{
    /* enter interrupt */
    rt_interrupt_enter();
    rt_tick_increase();
	  vApplicationTickHook();
    /* leave interrupt */
    rt_interrupt_leave();
}

void SystemInitHook(void)
{
    BOARD_ConfigMPU();

#if defined(RT_USING_SDRAM)
    extern int imxrt_sdram_init(void);
    imxrt_sdram_init();
#endif
}


/*
 * When PXP fetch images from FlexSPI flash, the default FlexSPI RX buffer
 * configuration does not meet the PXP bandwidth requirement. Reconfigure
 * here.
 */
void BOARD_ReconfigFlexSpiRxBuffer(void)
{
    uint32_t ahbcr;

    /* Disable I cache and D cache */
    if (SCB_CCR_IC_Msk == (SCB_CCR_IC_Msk & SCB->CCR))
    {
        SCB_DisableICache();
    }

    if (SCB_CCR_DC_Msk == (SCB_CCR_DC_Msk & SCB->CCR))
    {
        SCB_DisableDCache();
    }

    ahbcr = FLEXSPI->AHBCR;

    /* Temporarily disable prefetching while changing the buffer settings */
    FLEXSPI->AHBCR = ahbcr & ~(FLEXSPI_AHBCR_CACHABLEEN_MASK | FLEXSPI_AHBCR_PREFETCHEN_MASK);

    /* Wait for FlexSPI idle to make sure no flash data transfer. */
    while ((FLEXSPI->STS0 & FLEXSPI_STS0_ARBIDLE_MASK) == 0U)
    {
    }

    /* Allocate half of the prefetch buffer to the core */
    FLEXSPI->AHBRXBUFCR0[0] =
        FLEXSPI_AHBRXBUFCR0_PREFETCHEN_MASK | FLEXSPI_AHBRXBUFCR0_MSTRID(0) | FLEXSPI_AHBRXBUFCR0_BUFSZ(0x40);

    /* Disable dedicate prefetch buffer for DMA. */
    FLEXSPI->AHBRXBUFCR0[1] =
        FLEXSPI_AHBRXBUFCR0_PREFETCHEN_MASK | FLEXSPI_AHBRXBUFCR0_MSTRID(1) | FLEXSPI_AHBRXBUFCR0_BUFSZ(0x00);

    /* Disable dedicate prefetch buffer for DCP. */
    FLEXSPI->AHBRXBUFCR0[2] =
        FLEXSPI_AHBRXBUFCR0_PREFETCHEN_MASK | FLEXSPI_AHBRXBUFCR0_MSTRID(2) | FLEXSPI_AHBRXBUFCR0_BUFSZ(0x00);

    /* Other half of the buffer for other masters incl. PXP */
    FLEXSPI->AHBRXBUFCR0[3] =
        FLEXSPI_AHBRXBUFCR0_PREFETCHEN_MASK | FLEXSPI_AHBRXBUFCR0_MSTRID(3) | FLEXSPI_AHBRXBUFCR0_BUFSZ(0x40);

    FLEXSPI->AHBCR = ahbcr; /* Set AHBCR back to the original value */

    /* Enable I cache and D cache */
    SCB_EnableDCache();
    SCB_EnableICache();
}


/**
 * This function will initial rt1050 board.
 */
void rt_hw_board_init()
{
    BOARD_BootClockRUN();
	  BOARD_3V3_INIT_ON();
    Board_PinInit();
	  BOARD_USDHCClockConfiguration();
	  BOARD_ReconfigFlexSpiRxBuffer();
    SysTick_Config(SystemCoreClock / RT_TICK_PER_SECOND);
#ifdef RT_USING_COMPONENTS_INIT
    rt_components_board_init();
#endif

#ifdef RT_USING_CONSOLE
    rt_console_set_device(RT_CONSOLE_DEVICE_NAME);
#endif

#ifdef RT_USING_HEAP

#if defined(RT_USING_SDRAM) && defined(RT_USING_MEMHEAP_AS_HEAP)
    //rt_kprintf("sdram heap, begin: 0x%p, end: 0x%p\n", SDRAM_BEGIN, SDRAM_END);
    rt_system_heap_init((void *)SDRAM_BEGIN, (void *)SDRAM_END);

    //rt_kprintf("sram heap, begin: 0x%p, end: 0x%p\n", HEAP_BEGIN, HEAP_END);
    rt_memheap_init(&system_heap, "sram", (void *)HEAP_BEGIN, 0x8000);
#else
    rt_kprintf("sram heap, begin: 0x%p, end: 0x%p\n", HEAP_BEGIN, HEAP_END);
    rt_system_heap_init((void *)HEAP_BEGIN, (void *)HEAP_END);
#endif
#endif

	   //屏幕工作模式及参数初始化
	   lcd_init();
		 
}

/*
 * JEDEC reset of external serial flash in three steps:
 * 1) Disable interrupts and the data cache
 * 2) Do the JEDEC reset sequence
 * 3) Issue the NVIC_SystemReset() to do the actual reset
 *
 * Note: This function must be executing in RAM.
 * Note: The NVIC_SystemReset() call may take up to 3s to complete
 *       depending on compiler and Debug/Release build
 * Note: Function call only valid for targets running in/from
 *       flash - not for targets running in debugger and/or in RAM
 */
__attribute__((section("NonCacheable")))
void Updated_NVIC_SystemReset(void)
{
		#define CS  (1<<6)
		#define SCK (1<<7)
		#define SI  (1<<8)
		#define RESETMASK   (CS|SCK|SI)
		#define IGNOREPINS  ((1<<9)|(1<<10)|(1<<11)|(1<<1)|(1<<2)|(1<<3))
		#define LOW(__mask)   GPIO3->DR &= ~(__mask)  /* Set pin output to low level.*/
		#define HIGH(__mask)  GPIO3->DR |=  (__mask)  /* Set pin output to high level.*/

    __disable_irq();
    SCB_DisableDCache();

    /* Configure CS/SCK/SI as outputs and the other flexspi pins as inputs */
    CLOCK_EnableClock(kCLOCK_Gpio3);
    GPIO3->IMR &= ~(RESETMASK | IGNOREPINS);
    GPIO3->GDIR |= (RESETMASK);
    GPIO3->GDIR &= ~(IGNOREPINS);

    IOMUXC_SetPinMux(IOMUXC_GPIO_SD_B1_06_GPIO3_IO06,0);
    IOMUXC_SetPinMux(IOMUXC_GPIO_SD_B1_07_GPIO3_IO07,0);
    IOMUXC_SetPinMux(IOMUXC_GPIO_SD_B1_08_GPIO3_IO08,0);
    IOMUXC_SetPinMux(IOMUXC_GPIO_SD_B1_09_GPIO3_IO09,0);
    IOMUXC_SetPinMux(IOMUXC_GPIO_SD_B1_10_GPIO3_IO10,0);
    IOMUXC_SetPinMux(IOMUXC_GPIO_SD_B1_11_GPIO3_IO11,0);
    IOMUXC_SetPinMux(IOMUXC_GPIO_SD_B1_01_GPIO3_IO01,0);
    IOMUXC_SetPinMux(IOMUXC_GPIO_SD_B1_02_GPIO3_IO02,0);
    IOMUXC_SetPinMux(IOMUXC_GPIO_SD_B1_03_GPIO3_IO03,0);

    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B1_06_GPIO3_IO06, 0x10b0);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B1_07_GPIO3_IO07, 0x10b0);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B1_08_GPIO3_IO08, 0x10b0);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B1_09_GPIO3_IO09, 0x10b0);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B1_10_GPIO3_IO10, 0x10b0);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B1_11_GPIO3_IO11, 0x10b0);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B1_01_GPIO3_IO01, 0x10b0);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B1_02_GPIO3_IO02, 0x10b0);
    IOMUXC_SetPinConfig(IOMUXC_GPIO_SD_B1_03_GPIO3_IO03, 0x10b0);

    /* Reset sequence */
    HIGH(CS);
    LOW(SCK|SI);

    LOW(CS);
    HIGH(CS);
    HIGH(SI);

    LOW(CS);
    HIGH(CS);
    LOW(SI);

    LOW(CS);
    HIGH(CS);
    HIGH(SI);

    LOW(CS);
    HIGH(CS);

    /* Delay at least 110us */
    for (int i = 33000; i >= 0; i--) {
        __NOP();
    }

    /* Actual reset. This code is copied from NVIC_SystemReset() in core_cm7.h
       and must be copied here as MCUXpresso IDE (only for the Debug target)
       will keep the function in serial flash even if it is 'static inline'
       and called from a function placed in RAM and since we have resetted
       the serial flash using it results in a crash and not a reset. Manually
       copying the code seems to do the trick. */
    __DSB();                                                          /* Ensure all outstanding memory accesses included
                                                                         buffered write are completed before reset */
    SCB->AIRCR  = (uint32_t)((0x5FAUL << SCB_AIRCR_VECTKEY_Pos)    |
                             (SCB->AIRCR & SCB_AIRCR_PRIGROUP_Msk) |
                              SCB_AIRCR_SYSRESETREQ_Msk    );         /* Keep priority group unchanged */
    __DSB();                                                          /* Ensure completion of memory access */

    for(;;)                                                           /* wait until reset */
    {
        __NOP();
    }
}
 
 