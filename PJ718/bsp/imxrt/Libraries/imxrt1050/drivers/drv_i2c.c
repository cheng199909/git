/*
 * Copyright (c) 2006-2018, RT-Thread Development Team
 *
 * SPDX-License-Identifier: Apache-2.0
 *
 * Change Logs:
 * Date           Author       Notes

 * 2018-03-24     LaiYiKeTang add hardware iic
 * 2024-xx-xx     Optimized   eliminate code duplication
 */
#include "./delay/core_delay.h"   
#include <rtthread.h>
#include <rtdevice.h>
#include "board.h"
#include "fsl_gpio.h"
#include "fsl_lpi2c.h"
#include "drv_i2c.h"
#include "public.h"

/* 全局句柄和标志 */
lpi2c_master_handle_t g_m_handle1;
lpi2c_master_handle_t g_m_handle3;

volatile bool g_MasterCompletionFlag1 = false;
volatile bool g_MasterCompletionFlag3 = false;

/* 总线定义 */
#define I2C1BUS_NAME  "i2c1"
#define I2C2BUS_NAME  "i2c2" 
#define I2C3BUS_NAME  "i2c3"
#define I2C4BUS_NAME  "i2c4"

#define LPI2C_CLOCK_SOURCE_DIVIDER 5
#define LPI2C_CLOCK_FREQUENCY ((CLOCK_GetFreq(kCLOCK_Usb1PllClk) / 8) / (LPI2C_CLOCK_SOURCE_DIVIDER + 1U))

/* 总线结构体定义 */
#ifdef RT_USING_HW_I2C1
static struct rt1052_i2c_bus lpi2c1 = {
    .I2C = LPI2C1,
    .device_name = I2C1BUS_NAME,
};
#endif

#ifdef RT_USING_HW_I2C2
static struct rt1052_i2c_bus lpi2c2 = {
    .I2C = LPI2C2,
    .device_name = I2C2BUS_NAME,
};
#endif

#ifdef RT_USING_HW_I2C3
static struct rt1052_i2c_bus lpi2c3 = {
    .I2C = LPI2C3,
    .device_name = I2C3BUS_NAME,
};
#endif

#ifdef RT_USING_HW_I2C4
static struct rt1052_i2c_bus lpi2c4 = {
    .I2C = LPI2C4,
    .device_name = I2C4BUS_NAME,
};
#endif

#if (defined(RT_USING_HW_I2C1) || defined(RT_USING_HW_I2C2) || defined(RT_USING_HW_I2C3) || defined(RT_USING_HW_I2C4))

/* 前向声明 */
static rt_size_t imxrt_lpi2c_mst_xfer(struct rt_i2c_bus_device *bus,
                                    struct rt_i2c_msg msgs[],
                                    rt_uint32_t num);
                                    
static rt_size_t imxrt_i2c_slv_xfer(struct rt_i2c_bus_device *bus,
                                    struct rt_i2c_msg msgs[],
                                    rt_uint32_t num);
                                    
static rt_err_t imxrt_i2c_bus_control(struct rt_i2c_bus_device *bus,
                                      rt_uint32_t,
                                      rt_uint32_t);

/* 统一的操作函数结构体 */
static const struct rt_i2c_bus_device_ops imxrt_lpi2c_ops = {
    imxrt_lpi2c_mst_xfer,
    imxrt_i2c_slv_xfer,
    imxrt_i2c_bus_control,
};

/**
 * @brief 根据I2C控制器获取对应的句柄和完成标志
 * @param bus I2C总线结构体
 * @param handle 返回的句柄指针
 * @param completion_flag 返回的完成标志指针
 * @return 0成功，其他失败
 */
static rt_err_t imxrt_lpi2c_get_handle(struct rt1052_i2c_bus *bus, 
                                       lpi2c_master_handle_t **handle, 
                                       volatile bool **completion_flag)
{
    RT_ASSERT(bus != RT_NULL);
    RT_ASSERT(handle != RT_NULL);
    RT_ASSERT(completion_flag != RT_NULL);
    
    if (bus->I2C == LPI2C1) {
        *handle = &g_m_handle1;
        *completion_flag = &g_MasterCompletionFlag1;
        return RT_EOK;
    } else if (bus->I2C == LPI2C3) {
        *handle = &g_m_handle3;
        *completion_flag = &g_MasterCompletionFlag3;
        return RT_EOK;
    }
    
    return RT_ERROR;
}

/**
 * @brief I2C主传输完成回调函数
 */
static void I2C_Master_Callback(LPI2C_Type *base, lpi2c_master_handle_t *handle, 
                               status_t status, void *userData)
{
    if (status == kStatus_Success) {
        if (base == LPI2C1) {
            g_MasterCompletionFlag1 = true;
        } else if (base == LPI2C3) {
            g_MasterCompletionFlag3 = true;
        }
    }
}

/**
 * @brief I2C超时回调函数
 */
static uint32_t I2C_Timeout_Callback(uint8_t errorCode)
{
    rt_kprintf("I2C timeout error: %d\n", errorCode);
    return 0xFF;
}

/**
 * @brief 通用的I2C读取函数
 */
static rt_err_t imxrt_lpi2c_read(struct rt1052_i2c_bus *bus, uint8_t client_addr,
                                uint8_t *buffer, uint16_t size)
{
    lpi2c_master_handle_t *handle;
    volatile bool *completion_flag;
    lpi2c_master_transfer_t master_xfer = {0};
    status_t retval;
    rt_tick_t start_tick;
    rt_uint32_t timeout_ticks;
    
    if (imxrt_lpi2c_get_handle(bus, &handle, &completion_flag) != RT_EOK) {
        return RT_ERROR;
    }
    
    /* 配置传输参数 */
    master_xfer.slaveAddress = client_addr >> 1;
    master_xfer.direction = kLPI2C_Read;
    master_xfer.subaddress = 0;
    master_xfer.subaddressSize = 0;
    master_xfer.data = buffer;
    master_xfer.dataSize = size;
    master_xfer.flags = kLPI2C_TransferDefaultFlag;
    
    retval = LPI2C_MasterTransferNonBlocking(bus->I2C, handle, &master_xfer);
    if (retval != kStatus_Success) {
        rt_kprintf("I2C read start failed: %d\n", retval);
        return RT_ERROR;
    }
    
    /* 重置完成标志并等待传输完成 */
    *completion_flag = false;
    start_tick = rt_tick_get();
    timeout_ticks = rt_tick_from_millisecond(size * 20); /* 每字节20ms超时 */
    
    while (!(*completion_flag)) {
        if (rt_tick_get() - start_tick > timeout_ticks) {
            LPI2C_MasterTransferAbort(bus->I2C, handle);
            //rt_kprintf("I2C read timeout\n");
            return RT_ETIMEOUT;
        }
        rt_thread_mdelay(1);
    }
    
    *completion_flag = false;
    return RT_EOK;
}

/**
 * @brief 通用的I2C写入函数
 */
static rt_err_t imxrt_lpi2c_write(struct rt1052_i2c_bus *bus, uint8_t client_addr,
                                uint8_t *buffer, uint16_t size, rt_bool_t send_stop)
{
    lpi2c_master_handle_t *handle;
    volatile bool *completion_flag;
    lpi2c_master_transfer_t master_xfer = {0};
    status_t retval;
    rt_tick_t start_tick;
    rt_uint32_t timeout_ticks;
    
    if (imxrt_lpi2c_get_handle(bus, &handle, &completion_flag) != RT_EOK) {
        return RT_ERROR;
    }
    
    /* 配置传输参数 */
    master_xfer.slaveAddress = client_addr >> 1;
    master_xfer.direction = kLPI2C_Write;
    master_xfer.subaddress = 0;
    master_xfer.subaddressSize = 0;
    master_xfer.data = buffer;
    master_xfer.dataSize = size;
    master_xfer.flags = send_stop ? kLPI2C_TransferDefaultFlag : kLPI2C_TransferNoStopFlag;
    
    retval = LPI2C_MasterTransferNonBlocking(bus->I2C, handle, &master_xfer);
    if (retval != kStatus_Success) {
        rt_kprintf("I2C write start failed: %d\n", retval);
        return RT_ERROR;
    }
    
    /* 重置完成标志并等待传输完成 */
    *completion_flag = false;
    start_tick = rt_tick_get();
    timeout_ticks = rt_tick_from_millisecond(size * 20); /* 每字节10ms超时 */
    
    while (!(*completion_flag)) {
        if (rt_tick_get() - start_tick > timeout_ticks) {
            LPI2C_MasterTransferAbort(bus->I2C, handle);
            //rt_kprintf("I2C write timeout\n");
            return RT_ETIMEOUT;
        }
        rt_thread_mdelay(1);
    }
    
    *completion_flag = false;
    return RT_EOK;
}

/**
 * @brief 统一的I2C主设备传输函数
 */
static rt_size_t imxrt_lpi2c_mst_xfer(struct rt_i2c_bus_device *bus,
                                    struct rt_i2c_msg msgs[],
                                    rt_uint32_t num)
{
    struct rt1052_i2c_bus *rt1052_i2c;
    rt_size_t i;
    rt_err_t result;
    
    RT_ASSERT(bus != RT_NULL);
    RT_ASSERT(msgs != RT_NULL);
    
    rt1052_i2c = (struct rt1052_i2c_bus *)bus;
    rt1052_i2c->msg = msgs;
    rt1052_i2c->msg_ptr = 0;
    rt1052_i2c->msg_cnt = num;
    rt1052_i2c->dptr = 0;
    
    for (i = 0; i < num; i++) {
        switch (rt1052_i2c->msg[i].flags) {
        case RT_I2C_RD:
            result = imxrt_lpi2c_read(rt1052_i2c, rt1052_i2c->msg[i].addr,
                                    rt1052_i2c->msg[i].buf, rt1052_i2c->msg[i].len);
            if (result != RT_EOK) {
                rt_kprintf("I2C read failed at msg %d\n", i);
                goto cleanup;
            }
            break;
            
        case RT_I2C_WR:
            result = imxrt_lpi2c_write(rt1052_i2c, rt1052_i2c->msg[i].addr,
                                     rt1052_i2c->msg[i].buf, rt1052_i2c->msg[i].len, RT_TRUE);
            if (result != RT_EOK) {
                rt_kprintf("I2C write failed at msg %d\n", i);
                goto cleanup;
            }
            break;
            
        case RT_I2C_NO_STOP:
            result = imxrt_lpi2c_write(rt1052_i2c, rt1052_i2c->msg[i].addr,
                                     rt1052_i2c->msg[i].buf, rt1052_i2c->msg[i].len, RT_FALSE);
            if (result != RT_EOK) {
                //rt_kprintf("I2C write no-stop failed at msg %d\n", i);
                goto cleanup;
            }
            break;
            
        default:
            rt_kprintf("Unknown I2C message flags: 0x%04X\n", rt1052_i2c->msg[i].flags);
            goto cleanup;
        }
    }
    
cleanup:
    rt1052_i2c->msg = RT_NULL;
    rt1052_i2c->msg_ptr = 0;
    rt1052_i2c->msg_cnt = 0;
    rt1052_i2c->dptr = 0;
    
    return (result == RT_EOK) ? i : 0;
}

/* 保留原有的从设备传输和总线控制函数（基本不变） */
static rt_size_t imxrt_i2c_slv_xfer(struct rt_i2c_bus_device *bus,
                                   struct rt_i2c_msg msgs[],
                                   rt_uint32_t num)
{
    return 0;
}

static rt_err_t imxrt_i2c_bus_control(struct rt_i2c_bus_device *bus,
                                     rt_uint32_t cmd, rt_uint32_t arg)
{
    return RT_ERROR;
}

/**
 * @brief I2C GPIO初始化
 */
void imxrt_lpi2c_gpio_init(struct rt1052_i2c_bus *bus)
{
    RT_ASSERT(bus != RT_NULL);
    
    if (bus->I2C == LPI2C1) {
        IOMUXC_SetPinMux(IOMUXC_GPIO_AD_B1_00_LPI2C1_SCL, 1U);
        IOMUXC_SetPinMux(IOMUXC_GPIO_AD_B1_01_LPI2C1_SDA, 1U);
        IOMUXC_SetPinConfig(IOMUXC_GPIO_AD_B1_00_LPI2C1_SCL, 0xD8B0u);
        IOMUXC_SetPinConfig(IOMUXC_GPIO_AD_B1_01_LPI2C1_SDA, 0xD8B0u);
    } else if (bus->I2C == LPI2C2) {
        IOMUXC_SetPinMux(IOMUXC_GPIO_B0_04_LPI2C2_SCL, 1U);
        IOMUXC_SetPinMux(IOMUXC_GPIO_B0_05_LPI2C2_SDA, 1U);
        IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_04_LPI2C2_SCL, 0xD8B0u);
        IOMUXC_SetPinConfig(IOMUXC_GPIO_B0_05_LPI2C2_SDA, 0xD8B0u);
    } else if (bus->I2C == LPI2C3) {
        IOMUXC_SetPinMux(IOMUXC_GPIO_AD_B1_07_LPI2C3_SCL, 1U);
        IOMUXC_SetPinMux(IOMUXC_GPIO_AD_B1_06_LPI2C3_SDA, 1U);
        IOMUXC_SetPinConfig(IOMUXC_GPIO_AD_B1_07_LPI2C3_SCL, 0xD8B0u);
        IOMUXC_SetPinConfig(IOMUXC_GPIO_AD_B1_06_LPI2C3_SDA, 0xD8B0u);
    } else if (bus->I2C == LPI2C4) {
        IOMUXC_SetPinMux(IOMUXC_GPIO_EMC_12_LPI2C4_SCL, 1U);
        IOMUXC_SetPinMux(IOMUXC_GPIO_EMC_11_LPI2C4_SDA, 1U);
        IOMUXC_SetPinConfig(IOMUXC_GPIO_EMC_12_LPI2C4_SCL, 0xD8B0u);
        IOMUXC_SetPinConfig(IOMUXC_GPIO_EMC_11_LPI2C4_SDA, 0xD8B0u);
    } else {
        RT_ASSERT(RT_NULL);
    }
}

/**
 * @brief I2C控制器配置
 */
static rt_err_t imxrt_lpi2c_configure(struct rt1052_i2c_bus *bus, lpi2c_master_config_t *cfg)
{
    RT_ASSERT(bus != RT_NULL);
    RT_ASSERT(cfg != RT_NULL);
    
    imxrt_lpi2c_gpio_init(bus);
    bus->parent.ops = &imxrt_lpi2c_ops;
    
    LPI2C_MasterInit(bus->I2C, cfg, LPI2C_CLOCK_FREQUENCY);
    
    /* 创建非阻塞传输句柄 */
    if (bus->I2C == LPI2C1) {
        LPI2C_MasterTransferCreateHandle(bus->I2C, &g_m_handle1, I2C_Master_Callback, NULL);
    } else if (bus->I2C == LPI2C3) {
        LPI2C_MasterTransferCreateHandle(bus->I2C, &g_m_handle3, I2C_Master_Callback, NULL);
    }
    
    return RT_EOK;
}

#endif

/**
 * @brief I2C驱动初始化
 */
int rt_hw_i2c_init(void)
{
#if (defined(RT_USING_HW_I2C1) || defined(RT_USING_HW_I2C2) || defined(RT_USING_HW_I2C3) || defined(RT_USING_HW_I2C4))
    lpi2c_master_config_t masterConfig = {0};
    
    /* 时钟设置 */
    CLOCK_SetMux(kCLOCK_Lpi2cMux, 0); 
    CLOCK_SetDiv(kCLOCK_Lpi2cDiv, 5);
#endif

#if defined(RT_USING_HW_I2C1)
    LPI2C_MasterGetDefaultConfig(&masterConfig);
#if defined(HW_I2C1_BADURATE_400kHZ)
    masterConfig.baudRate_Hz = 400000U;
#elif defined(HW_I2C1_BADURATE_100kHZ)
    masterConfig.baudRate_Hz = 100000U;
#endif
    imxrt_lpi2c_configure(&lpi2c1, &masterConfig);
    rt_i2c_bus_device_register(&lpi2c1.parent, lpi2c1.device_name);
#endif

#if defined(RT_USING_HW_I2C2)
    LPI2C_MasterGetDefaultConfig(&masterConfig);
#if defined(HW_I2C2_BADURATE_400kHZ)
    masterConfig.baudRate_Hz = 400000U;
#elif defined(HW_I2C2_BADURATE_100kHZ)
    masterConfig.baudRate_Hz = 100000U;
#endif
    imxrt_lpi2c_configure(&lpi2c2, &masterConfig);
    rt_i2c_bus_device_register(&lpi2c2.parent, lpi2c2.device_name);
#endif

#if defined(RT_USING_HW_I2C3)
    LPI2C_MasterGetDefaultConfig(&masterConfig);
#if defined(HW_I2C3_BADURATE_400kHZ)
    masterConfig.baudRate_Hz = 400000U;
#elif defined(HW_I2C3_BADURATE_100kHZ)
    masterConfig.baudRate_Hz = 100000U;
#endif
    imxrt_lpi2c_configure(&lpi2c3, &masterConfig);
    rt_i2c_bus_device_register(&lpi2c3.parent, lpi2c3.device_name);
#endif

#if defined(RT_USING_HW_I2C4)
    LPI2C_MasterGetDefaultConfig(&masterConfig);
#if defined(HW_I2C4_BADURATE_400kHZ)
    masterConfig.baudRate_Hz = 400000U;
#elif defined(HW_I2C4_BADURATE_100kHZ)
    masterConfig.baudRate_Hz = 100000U;
#endif
    imxrt_lpi2c_configure(&lpi2c4, &masterConfig);
    rt_i2c_bus_device_register(&lpi2c4.parent, lpi2c4.device_name);
#endif

    return 0;
}
INIT_BOARD_EXPORT(rt_hw_i2c_init);