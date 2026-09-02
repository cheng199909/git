/*
 * Copyright (c) 2006-2018, RT-Thread Development Team
 *
 * SPDX-License-Identifier: Apache-2.0
 *
 * Change Logs:
 * Date           Author       Notes
 * 2017-10-10     Tanek        the first version
 */

#ifndef __DRV_UART_H__
#define __DRV_UART_H__
#include "drv_pin.h"
int imxrt_hw_uart_init(void);

#define RS4852_TX_RX_EN_PIN   (GET_PIN(2,31))    //MDT143
#define UART_4852_REV           0
#define UART_4852_SEND          1

#define RS4851_TX_RX_EN_PIN   (GET_PIN(2,30))   //³äµç°å
#define UART_4851_REV           0
#define UART_4851_SEND          1
#endif
