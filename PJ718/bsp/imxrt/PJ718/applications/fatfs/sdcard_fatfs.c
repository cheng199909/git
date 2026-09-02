/*
 * Copyright (c) 2015, Freescale Semiconductor, Inc.
 * Copyright 2016-2017 NXP
 * All rights reserved.
 *
 * SPDX-License-Identifier: BSD-3-Clause
 */
#include <rthw.h>
#include <rtthread.h>
#include <stdio.h>
#include <string.h>
#include "fsl_sd.h"
#include "ff.h"
#include "diskio.h"
#include "fsl_sd_disk.h"
#include "board.h"
#include "fsl_common.h"
#include "data_process.h"
#include "public.h"
#include "parameter.h"

rt_mutex_t sd_access_mutex = RT_NULL;

/*******************************************************************************
 * Definitions
 ******************************************************************************/
#define DEMO_SDCARD_POWER_CTRL_FUNCTION_EXIST
/* buffer size (in byte) for read/write operations */
#define BUFFER_SIZE (100U)
/*******************************************************************************
 * Prototypes
 ******************************************************************************/
void BOARD_PowerOffSDCARD(void);
void BOARD_PowerOnSDCARD(void);


/*******************************************************************************
 * Variables
 ******************************************************************************/
static FATFS g_fileSystem; /* File system object */
static FIL g_fileObject;   /* File object */
DWORD space_sd[2];

typedef struct
{
    uint8_t UsbOn;
    uint8_t Mounted;
    uint8_t SkipN;
    rt_thread_t CtlTh;
} t_FatCtl;

static t_FatCtl FatCtl;

FIL* get_fileobj(void)
{
    return &g_fileObject;
}
/* @brief decription about the read/write buffer
 * The size of the read/write buffer should be a multiple of 512, since SDHC/SDXC card uses 512-byte fixed
 * block length and this driver example is enabled with a SDHC/SDXC card.If you are using a SDSC card, you
 * can define the block length by yourself if the card supports partial access.
 * The address of the read/write buffer should align to the specific DMA data buffer address align value if
 * DMA transfer is used, otherwise the buffer address is not important.
 * At the same time buffer address/size should be aligned to the cache line size if cache is supported.
 */
SDK_ALIGN(uint8_t g_bufferWrite[SDK_SIZEALIGN(BUFFER_SIZE, SDMMC_DATA_BUFFER_ALIGN_CACHE)],
          MAX(SDMMC_DATA_BUFFER_ALIGN_CACHE, SDMMCHOST_DMA_BUFFER_ADDR_ALIGN));
SDK_ALIGN(uint8_t g_bufferRead[SDK_SIZEALIGN(BUFFER_SIZE, SDMMC_DATA_BUFFER_ALIGN_CACHE)],
          MAX(SDMMC_DATA_BUFFER_ALIGN_CACHE, SDMMCHOST_DMA_BUFFER_ADDR_ALIGN));
/*! @brief SDMMC host detect card configuration */
static const sdmmchost_detect_card_t s_sdCardDetect = {
#ifndef BOARD_SD_DETECT_TYPE
    .cdType = kSDMMCHOST_DetectCardByGpioCD,
#else
    .cdType = BOARD_SD_DETECT_TYPE,
#endif
    .cdTimeOut_ms = (~0U),
};

/*! @brief SDMMC card power control configuration */
#if defined DEMO_SDCARD_POWER_CTRL_FUNCTION_EXIST
static const sdmmchost_pwr_card_t s_sdCardPwrCtrl = {
    .powerOn          = BOARD_PowerOnSDCARD,
    .powerOnDelay_ms  = 500U,
    .powerOff         = BOARD_PowerOffSDCARD,
    .powerOffDelay_ms = 0U,
};
#endif
/*!
 * @brief wait card insert function.
 */
static status_t sdcardWaitCardInsert(void)
{
    /* Save host information. */
    g_sd.host.base           = SD_HOST_BASEADDR;
    g_sd.host.sourceClock_Hz = SD_HOST_CLK_FREQ;
    /* card detect type */
    g_sd.usrParam.cd = &s_sdCardDetect;
#if defined DEMO_SDCARD_POWER_CTRL_FUNCTION_EXIST
    g_sd.usrParam.pwr = &s_sdCardPwrCtrl;
#endif
    /* SD host init function */
    if (SD_HostInit(&g_sd) != kStatus_Success)
    {
        rt_kprintf("\r\nSD host init fail\r\n");
        return kStatus_Fail;
    }
    /* power off card */
    SD_PowerOffCard(g_sd.host.base, g_sd.usrParam.pwr);
    /* wait card insert */
    if (SD_WaitCardDetectStatus(SD_HOST_BASEADDR, &s_sdCardDetect, true) == kStatus_Success)
    {
        rt_kprintf("\r\nCard inserted.\r\n");
        /* power on the card */
        SD_PowerOnCard(g_sd.host.base, g_sd.usrParam.pwr);
    }
    else
    {
        rt_kprintf("\r\nCard detect fail.\r\n");
        return kStatus_Fail;
    }
    return kStatus_Success;
}


/*******************************************************************************
 * Code
 ******************************************************************************/
void BOARD_PowerOffSDCARD(void)
{
    /*
        Do nothing here.

        SD card will not be detected correctly if the card VDD is power off,
       the reason is caused by card VDD supply to the card detect circuit, this issue is exist on EVK board rev A1 and
       A2.

        If power off function is not implemented after soft reset and prior to SD Host initialization without
       remove/insert card,
       a UHS-I card may not reach its highest speed mode during the second card initialization.
       Application can avoid this issue by toggling the SD_VDD (GPIO) before the SD host initialization.
    */
}

void BOARD_PowerOnSDCARD(void)
{
    BOARD_USDHC_SDCARD_POWER_CONTROL(true);
}


DWORD get_disk_free_space(DWORD* space_data)
{
    const TCHAR driverNumberBuffer[3U] = {SDDISK + '0', ':', '/'};
    FATFS *pfs;
    DWORD fre_clust;
    DWORD fre_size;
    DWORD tot_size;
    uint8_t result;

    (void)space_data;
    pfs = &g_fileSystem;
    fre_clust = 0U;
    fre_size = 0U;
    tot_size = 0U;
    FatFs_NeedFs();
    switch (UsbMsc_HostOn())
    {
        case 0U:
            result = f_getfree(driverNumberBuffer, &fre_clust, &pfs);
            break;
        default:
            result = FR_NOT_ENABLED;
            break;
    }
    switch (result)
    {
        case FR_OK:
            tot_size = (pfs->n_fatent - 2) * pfs->csize / 2;
            space_sd[0] = tot_size / 1024;
            fre_size = fre_clust * pfs->csize / 2;
            space_sd[1] = fre_size / 1024;
            break;
        default:
            if (UsbMsc_HostOn() == 0U)
            {
                rt_kprintf("f_getfree err : %d \r\n", result);
            }
            break;
    }
    return fre_size;
}


/* CMD8/6502 等偶发失败：上电后稳定 + CardInit 重试 */
static status_t sdcardCardInitRetry(uint8_t max_try)
{
    status_t st;
    uint8_t i;
    uint8_t n;

    st = kStatus_Fail;
    n = max_try;
    if (n < 1U)
    {
        n = 1U;
    }

    for (i = 0U; i < n; i++)
    {
        /* 上电后给卡一点稳定时间，降低 CMD8 失败 */
        rt_thread_mdelay(200);
        st = SD_CardInit(&g_sd);
        if (st == kStatus_Success)
        {
            rt_kprintf("SD_CardInit OK (try %u)\r\n", (unsigned)(i + 1U));
            break;
        }

        rt_kprintf("SD_CardInit fail %d (try %u/%u), power cycle\r\n",
                   (int)st, (unsigned)(i + 1U), (unsigned)n);
        SD_PowerOffCard(g_sd.host.base, g_sd.usrParam.pwr);
        rt_thread_mdelay(100);
        SD_PowerOnCard(g_sd.host.base, g_sd.usrParam.pwr);
    }

    return st;
}

int fatfs_init(void)
{
    rt_kprintf("fatfs_init....\r\n");
    FRESULT error;
    const TCHAR driverNumberBuffer[3U] = {SDDISK + '0', ':', '/'};

    if (sdcardWaitCardInsert() != kStatus_Success)
    {
        return -1;
    }

    /* 先主动 CardInit（带重试），再 mount，避免 MSC 读扇区时卡未就绪 */
    if (sdcardCardInitRetry(3U) != kStatus_Success)
    {
        rt_kprintf("SD card init failed after retry\r\n");
        return -1;
    }

    sd_access_mutex = rt_mutex_create("sdmux", RT_IPC_FLAG_FIFO);
    if (sd_access_mutex == RT_NULL)
    {
        rt_kprintf("Create sd_access_mutex failed.\r\n");
        return -1;
    }

    error = f_mount(&g_fileSystem, driverNumberBuffer, 1U);

#if FF_USE_MKFS
    if (error == FR_NO_FILESYSTEM)
    {
        BYTE work[FF_MAX_SS];
        rt_kprintf("No filesystem found, creating...\r\n");
        if (f_mkfs(driverNumberBuffer, FM_ANY, 0U, work, sizeof work))
        {
            rt_kprintf("Make file system failed.\r\n");
            return -1;
        }
        error = f_mount(&g_fileSystem, driverNumberBuffer, 1U);
        if (error)
        {
            rt_kprintf("Mount after mkfs failed: %d\r\n", error);
            return -1;
        }
    }
    else
#endif
    if (error)
    {
        rt_kprintf("Mount volume failed: %d\r\n", error);
        return -1;
    }

#if (FF_FS_RPATH >= 2U)
    error = f_chdrive((char const *)&driverNumberBuffer[0U]);
    if (error)
    {
        rt_kprintf("Change drive failed.\r\n");
        return -1;
    }
#endif

    rt_kprintf("disk free space:%ld\n", get_disk_free_space(RT_NULL));
    FatCtl.Mounted = 1U;
    FatCtl.UsbOn = 0U;
    FatCtl.SkipN = 0U;
    FatCtl.CtlTh = RT_NULL;
    return 0;
}

/*******************************************************************************
 * USB exclusive: one filesystem owner
 ******************************************************************************/
static void FsPath(TCHAR *path)
{
    path[0] = (TCHAR)(SDDISK + '0');
    path[1] = (TCHAR)':';
    path[2] = (TCHAR)0;
}

static status_t FsCardReady(void)
{
    status_t st;

    st = kStatus_Fail;
    if (g_sd.isHostReady != 0U)
    {
        SD_HostReset(&(g_sd.host));
        st = SD_CardInit(&g_sd);
    }
    return st;
}

uint8_t UsbMsc_IsOn(void)
{
    uint8_t on;

    on = 0U;
    switch (FatCtl.UsbOn)
    {
        case 0U:
            on = 0U;
            break;
        default:
            on = 1U;
            break;
    }
    return on;
}

uint8_t FatFs_IsCtl(void)
{
    uint8_t on;

    on = 0U;
    if (FatCtl.CtlTh == rt_thread_self())
    {
        on = 1U;
    }
    return on;
}

void FatFs_Hold(void)
{
    FatCtl.UsbOn = 1U;
}

void FatFs_GiveUsb(void)
{
    TCHAR path[3];
    FRESULT fr;

    fr = FR_OK;
    FsPath(path);
    FatCtl.CtlTh = rt_thread_self();
    FatCtl.UsbOn = 1U;
    if (FatCtl.Mounted != 0U)
    {
        log_file_close();
        fr = f_mount((FATFS *)0, path, 0U);
        FatCtl.Mounted = 0U;
        rt_kprintf("FatFS umount for USB fr=%d\r\n", (int)fr);
    }
    FatCtl.CtlTh = RT_NULL;
}

uint8_t FatFs_IsMounted(void)
{
    uint8_t on;

    on = 0U;
    switch (FatCtl.Mounted)
    {
        case 0U:
            on = 0U;
            break;
        default:
            on = 1U;
            break;
    }
    return on;
}

static void FsDoMount(void)
{
    TCHAR path[3];
    FRESULT fr;
    status_t st;

    fr = FR_NOT_READY;
    st = kStatus_Fail;
    FsPath(path);
    FatCtl.CtlTh = rt_thread_self();
    st = FsCardReady();
    switch ((st == kStatus_Success) ? 1U : 0U)
    {
        case 1U:
            fr = f_mount(&g_fileSystem, path, 1U);
            break;
        default:
            break;
    }
    switch ((fr == FR_OK) ? 1U : 0U)
    {
        case 1U:
            FatCtl.Mounted = 1U;
            FatCtl.UsbOn = 0U;
            FatCtl.SkipN = 0U;
            break;
        default:
            break;
    }
    FatCtl.CtlTh = RT_NULL;
    rt_kprintf("FatFS need remount st=%d fr=%d\r\n", (int)st, (int)fr);
}

void FatFs_NeedFs(void)
{
    uint8_t step;

    step = 0U;
    if (FatCtl.Mounted == 0U)
    {
        step = 1U;
    }
    if ((step == 1U) && (UsbMsc_HostOn() != 0U))
    {
        step = 2U;
    }
    switch (step)
    {
        case 1U:
            FsDoMount();
            break;
        case 2U:
            if (FatCtl.SkipN == 0U)
            {
                FatCtl.SkipN = 1U;
                rt_kprintf("FatFS skip remount, USB host on\r\n");
            }
            break;
        default:
            break;
    }
}

void FatFs_GiveFs(void)
{
    FatFs_NeedFs();
}
