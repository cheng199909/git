/*
 * Copyright (c) 2006-2018,forlinx
 *
 * SPDX-License-Identifier: Apache-2.0
 *
 * Change Logs:
 * Date           Author       Notes
 * 2019-03-01     zhang        first version
 */
 #include <rtdevice.h>
 #include "fsl_gpio.h"
 #include "fsl_common.h"
 #include "fsl_iomuxc.h"
 #include "fsl_common.h"
 #include "pad_config.h"
 #include "drv_pin.h"
 #define LED_PIN         GET_PIN(1,9)
 

 #define GTP_RST_INT_PAD_CONFIG_DATA    (SRE_0_SLOW_SLEW_RATE| \
																				DSE_6_R0_6| \
																				SPEED_1_MEDIUM_100MHz| \
																				ODE_0_OPEN_DRAIN_DISABLED| \
																				PKE_1_PULL_KEEPER_ENABLED| \
																				PUE_0_KEEPER_SELECTED| \
																				PUS_2_100K_OHM_PULL_UP| \
																				HYS_0_HYSTERESIS_DISABLED) 

int led_init(void);
int led_on(rt_base_t pin);
int led_off(rt_base_t pin);
int led_toggle(rt_base_t pin);

int valve_init(void);
int valve_on(void);
int valve_off(void);
int valve_toggle(void);
