/*
 * Copyright (c) 2015, Freescale Semiconductor, Inc.
 * Copyright 2016-2018 NXP
 * All rights reserved.
 *
 * SPDX-License-Identifier: BSD-3-Clause
 */

#include <stdbool.h>
#include <stdint.h>
#include <rthw.h>
#include <rtthread.h>
#include "fsl_sdmmc_event.h"

/*******************************************************************************
 * Definitons
 ******************************************************************************/
 #define configTICK_RATE_HZ (1000)
/*! @brief Convert the milliseconds to ticks in FreeRTOS. */
#define MSEC_TO_TICK(msec) \
    (((uint32_t)(msec) + 500uL / (uint32_t)configTICK_RATE_HZ) * (uint32_t)configTICK_RATE_HZ / 1000uL)

/*******************************************************************************
 * Prototypes
 ******************************************************************************/
/*!
 * @brief Get event instance.
 * @param eventType The event type
 * @return The event instance's pointer.
 */
static rt_sem_t *SDMMCEVENT_GetInstance(sdmmc_event_t eventType);

/*******************************************************************************
 * Variables
 ******************************************************************************/
/*! @brief Transfer complete event. */
static  rt_sem_t   g_eventTransferComplete;
/*! @brief Card detect event. */
static  rt_sem_t   g_eventCardDetect;

/*******************************************************************************
 * Code
 ******************************************************************************/
static rt_sem_t *SDMMCEVENT_GetInstance(sdmmc_event_t eventType)
{
    rt_sem_t * event;

    switch (eventType)
    {
        case kSDMMCEVENT_TransferComplete:
            event = &g_eventTransferComplete;
            break;
        case kSDMMCEVENT_CardDetect:
            event = &g_eventCardDetect;
            break;
        default:
            event = NULL;
            break;
    }
    return event;
}

bool SDMMCEVENT_Create(sdmmc_event_t eventType)
{
    rt_sem_t *event = SDMMCEVENT_GetInstance(eventType);
    
    if (event)
    {
        *event = rt_sem_create("SDMMCEVENT",0,RT_IPC_FLAG_FIFO);
        if (event == NULL)
        {
            return false;
        }
        return true;
    }
    else
    {
        return false;
    }
}

bool SDMMCEVENT_Wait(sdmmc_event_t eventType, uint32_t timeoutMilliseconds)
{
    uint32_t timeoutTicks;
    rt_sem_t *event = SDMMCEVENT_GetInstance(eventType);

    if (timeoutMilliseconds && event && (*event != 0U))
    {
        if (timeoutMilliseconds == ~0U)
        {
            timeoutTicks = RT_WAITING_FOREVER;
        }
        else
        {
            timeoutTicks = MSEC_TO_TICK(timeoutMilliseconds);
        }
        if (rt_sem_take(*event, timeoutTicks) == RT_ERROR)
        {
            return false; /* timeout */
        }
        else
        {
            return true; /* event taken */
        }
    }
    else
    {
        return false;
    }
}

bool SDMMCEVENT_Notify(sdmmc_event_t eventType)
{
    rt_sem_t *event = SDMMCEVENT_GetInstance(eventType);
    rt_err_t  xResult;
    if (event && (*event != 0U))
    {
        xResult = rt_sem_release(*event);
        if (xResult != RT_ERROR)
        {
            return true;
        }
        else
        {
            return false;
        }
    }
    else
    {
        return false;
    }
}

void SDMMCEVENT_Delete(sdmmc_event_t eventType)
{
    rt_sem_t *event = SDMMCEVENT_GetInstance(eventType);

    if (event && (*event != 0U))
    {
        rt_sem_delete(*event);
    }
}

void SDMMCEVENT_Delay(uint32_t milliseconds)
{
    rt_thread_mdelay(MSEC_TO_TICK(milliseconds));
}
