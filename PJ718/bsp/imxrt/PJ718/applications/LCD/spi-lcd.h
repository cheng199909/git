#ifndef _SPI_LCD_H
#define _SPI_LCD_H
#include "fsl_common.h"
#include "pad_config.h"
#include "drv_pin.h"
#include "fsl_iomuxc.h"
#include "fsl_gpio.h"

#define GTP_RST_INT_PAD_CONFIG_DATA     (SRE_0_SLOW_SLEW_RATE| \
																				DSE_6_R0_6| \
																				SPEED_1_MEDIUM_100MHz| \
																				ODE_0_OPEN_DRAIN_DISABLED| \
																				PKE_1_PULL_KEEPER_ENABLED| \
																				PUE_0_KEEPER_SELECTED| \
																				PUS_2_100K_OHM_PULL_UP| \
																				HYS_0_HYSTERESIS_DISABLED)   


#define LCD_RES         (GPIO2)
#define LCD_RES_PIN     (20U) 

#define LCD_SPI_CLK     (GPIO2)
#define LCD_SPI_CLK_PIN (23U) 

#define LCD_SPI_SDO     (GPIO2)
#define LCD_SPI_SDO_PIN (22U) 


#define LCD_SPI_CS      (GPIO2)
#define LCD_SPI_CS_PIN  (27U) 

#define LCD_RST_INIT()\
                      {                                                                               \
												\
												gpio_pin_config_t sw_config = {kGPIO_DigitalOutput,                          \
																											 0,                                             \
																											 kGPIO_NoIntmode,                               \
																											 };                                             \
																											 GPIO_PinInit(LCD_RES, LCD_RES_PIN, &sw_config);\
											}
 
#define reset(n)        {GPIO_PinWrite(LCD_RES, LCD_RES_PIN, n?PIN_HIGH:PIN_LOW); } 


#define LCD_SPI_CLK_INIT()                                                                                    \
											{                                                                                       \
												      \
												      gpio_pin_config_t sw_config = {                                                 \
															kGPIO_DigitalOutput,                                                            \
															0,                                                                              \
															kGPIO_NoIntmode,                                                                \
													                                  };                                                                                  \
													GPIO_PinInit(LCD_SPI_CLK, LCD_SPI_CLK_PIN, &sw_config); \
											}
											
#define sclb(n) {GPIO_PinWrite(LCD_SPI_CLK, LCD_SPI_CLK_PIN,n?PIN_HIGH:PIN_LOW); } 


#define LCD_SPI_SDO_INIT()                                                       \
											{                                                          \
													                                                       \
												      \
												      gpio_pin_config_t sw_config = {                    \
															kGPIO_DigitalOutput,                                                            \
															0,                                                                              \
															kGPIO_NoIntmode,                                                                \
													                                  };                                                                                  \
													GPIO_PinInit(LCD_SPI_SDO, LCD_SPI_SDO_PIN, &sw_config); \
											}
#define sdi(n) {GPIO_PinWrite(LCD_SPI_SDO, LCD_SPI_SDO_PIN, n?PIN_HIGH:PIN_LOW); } 


#define LCD_SPI_CS_INIT()                                                         \
											{                                                                                       \
													                                                        \
												      \
												      gpio_pin_config_t sw_config = {                                                 \
															kGPIO_DigitalOutput,                                                            \
															0,                                                                              \
															kGPIO_NoIntmode,                                                                \
													                                  };                                                                                  \
													GPIO_PinInit(LCD_SPI_CS, LCD_SPI_CS_PIN, &sw_config); \
											}

#define csb(n) {GPIO_PinWrite(LCD_SPI_CS, LCD_SPI_CS_PIN, n?PIN_HIGH:PIN_LOW); } 

void lcd_init(void);
void EnterSleep(void);
void ExitSleep(void);
#endif
