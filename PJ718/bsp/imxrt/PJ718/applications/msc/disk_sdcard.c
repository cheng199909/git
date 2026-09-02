/*
 * Copyright (c) 2015 - 2016, Freescale Semiconductor, Inc.
 * Copyright 2016 - 2017, 2019 NXP
 * All rights reserved.
 *
 * SPDX-License-Identifier: BSD-3-Clause
 */
#include "parameter.h"
#include "drv_pin.h"
#include <rtdevice.h>
#include "usb_device_config.h"
#include "usb.h"
#include "usb_device.h"
#include "usb_device_class.h"
#include "usb_device_msc.h"
#include "usb_device_ch9.h"
#include "usb_device_descriptor.h"
#include "fsl_device_registers.h"
#include "disk_sdcard.h"
#include "board.h"
#include "fsl_debug_console.h"
#include <stdio.h>
#include <stdlib.h>
#if (defined(FSL_FEATURE_SOC_SYSMPU_COUNT) && (FSL_FEATURE_SOC_SYSMPU_COUNT > 0U))
#include "fsl_sysmpu.h"
#endif /* FSL_FEATURE_SOC_SYSMPU_COUNT */

#if ((defined FSL_FEATURE_SOC_USBPHY_COUNT) && (FSL_FEATURE_SOC_USBPHY_COUNT > 0U))
#include "usb_phy.h"
#endif

#include "fsl_sd.h"
#include "fsl_sd_disk.h"

/*******************************************************************************
 * Definitions
 ******************************************************************************/

/*******************************************************************************
  * Prototypes
  ******************************************************************************/
void BOARD_InitHardware(void);
void USB_DeviceClockInit(void);
void USB_DeviceIsrEnable(void);
#if USB_DEVICE_CONFIG_USE_TASK
void USB_DeviceTaskFn(void *deviceHandle);
#endif

/*******************************************************************************
 * Variables
 ******************************************************************************/
USB_DMA_INIT_DATA_ALIGN(USB_DATA_ALIGN_SIZE)
usb_device_inquiry_data_fromat_struct_t g_InquiryInfo = {
    (USB_DEVICE_MSC_UFI_PERIPHERAL_QUALIFIER << USB_DEVICE_MSC_UFI_PERIPHERAL_QUALIFIER_SHIFT) |
        USB_DEVICE_MSC_UFI_PERIPHERAL_DEVICE_TYPE,
    (uint8_t)(USB_DEVICE_MSC_UFI_REMOVABLE_MEDIUM_BIT << USB_DEVICE_MSC_UFI_REMOVABLE_MEDIUM_BIT_SHIFT),
    USB_DEVICE_MSC_UFI_VERSIONS,
    0x02,
    USB_DEVICE_MSC_UFI_ADDITIONAL_LENGTH,
    {0x00, 0x00, 0x00},
    {'N', 'X', 'P', ' ', 'S', 'E', 'M', 'I'},
    {'N', 'X', 'P', ' ', 'M', 'A', 'S', 'S', ' ', 'S', 'T', 'O', 'R', 'A', 'G', 'E'},
    {'0', '0', '0', '1'}};
USB_DMA_INIT_DATA_ALIGN(USB_DATA_ALIGN_SIZE)
usb_device_mode_parameters_header_struct_t g_ModeParametersHeader = {
    /*refer to ufi spec mode parameter header*/
    0x0000, /*!< Mode Data Length*/
    0x00,   /*!<Default medium type (current mounted medium type)*/
    0x00,   /*!MODE SENSE command, a Write Protected bit of zero indicates the medium is write enabled*/
    {0x00, 0x00, 0x00, 0x00} /*!<This bit should be set to zero*/
};
/* Data structure of msc device, store the information ,such as class handle */
usb_msc_struct_t g_msc;

USB_DMA_NONINIT_DATA_ALIGN(USB_DATA_ALIGN_SIZE) uint32_t g_mscReadRequestBuffer[USB_DEVICE_MSC_READ_BUFF_SIZE >> 2];
#if (defined(USB_DEVICE_MSC_USE_WRITE_TASK) && (USB_DEVICE_MSC_USE_WRITE_TASK > 0))

USB_DMA_NONINIT_DATA_ALIGN(USB_DATA_ALIGN_SIZE)
uint32_t g_mscWriteRequestBuffer[USB_DEVICE_MSC_WRITE_BUFF_NUM][USB_DEVICE_MSC_WRITE_BUFF_SIZE >> 2];

#else

USB_DMA_NONINIT_DATA_ALIGN(USB_DATA_ALIGN_SIZE) uint32_t g_mscWriteRequestBuffer[USB_DEVICE_MSC_WRITE_BUFF_SIZE >> 2];

#endif

volatile uint8_t g_sdhcTransferFailedFlag; /* SDHC transfer status. 0 means success, 1 means failed. */
sd_card_t *usbDeviceMscCard;

/************************ MACRO ************************/
#define USB_SOF_POLL_MS  50U
#define USB_SOF_DEAD_N   5U
#define USB_SOF_WAIT_N   20U

/************************ TYPE ************************/
typedef struct
{
    uint8_t  Enumed;
    uint8_t  SofLive;
    uint8_t  GotSof;
    uint8_t  SameCnt;
    uint16_t LastFrm;
    uint8_t  ReqUmount;
    uint8_t  ReqMount;
    uint8_t  RstLog;
} t_UsbLink;

/************************ GLOBAL ************************/
static t_UsbLink UsbLink;
ALIGN(RT_ALIGN_SIZE)
static char UsbLinkStk[2048];
static struct rt_thread UsbLinkThd;

#if (defined(USB_DEVICE_MSC_USE_WRITE_TASK) && (USB_DEVICE_MSC_USE_WRITE_TASK > 0))
rt_mq_t g_writeBufferHandle;
rt_mq_t  g_writeTaskHandle;
struct rt_thread g_usbWriteTaskHandle;
#endif

/*******************************************************************************
 * Code
 ******************************************************************************/
uint8_t UsbMsc_HostOn(void)
{
    uint8_t on;

    on = 0U;
    if (UsbLink.Enumed != 0U)
    {
        on = 1U;
    }
    if (UsbLink.SofLive != 0U)
    {
        on = 1U;
    }
    return on;
}

static void MscHoldSd(uint8_t on)
{
    g_msc.SdHold = on;
}

static void MscClrErr(void)
{
    g_msc.read_write_error = 0U;
}

static void UsbOnReset(void)
{
    g_msc.attach = 0U;
    g_msc.currentConfiguration = 0U;
    MscClrErr();
    switch (UsbLink.RstLog)
    {
        case 0U:
            UsbLink.RstLog = 1U;
            rt_kprintf("USB bus reset\r\n");
            break;
        default:
            break;
    }
}

static void UsbOnConfig(uint8_t cfg)
{
    uint8_t step;

    step = 0U;
    if (cfg == 0U)
    {
        step = 1U;
    }
    if (cfg == USB_MSC_CONFIGURE_INDEX)
    {
        step = 2U;
    }
    switch (step)
    {
        case 1U:
            g_msc.attach = 0U;
            g_msc.currentConfiguration = 0U;
            break;
        case 2U:
            g_msc.attach = 1U;
            g_msc.currentConfiguration = cfg;
            MscHoldSd(1U);
            UsbLink.Enumed = 1U;
            UsbLink.SameCnt = 0U;
            UsbLink.SofLive = 1U;
            UsbLink.ReqUmount = 1U;
            FatFs_Hold();
            break;
        default:
            break;
    }
}

static void UsbOnDetach(void)
{
    g_msc.attach = 0U;
    g_msc.currentConfiguration = 0U;
    UsbLink.Enumed = 0U;
    UsbLink.SofLive = 0U;
    UsbLink.GotSof = 0U;
    UsbLink.ReqMount = 1U;
    UsbLink.RstLog = 0U;
    MscHoldSd(0U);
    MscClrErr();
}

static void UsbFrmUpd(uint16_t frm)
{
    uint8_t same;

    same = 0U;
    if (frm == UsbLink.LastFrm)
    {
        same = 1U;
    }
    switch (same)
    {
        case 1U:
            if (UsbLink.SameCnt < 255U)
            {
                UsbLink.SameCnt++;
            }
            break;
        default:
            UsbLink.SameCnt = 0U;
            UsbLink.GotSof = 1U;
            UsbLink.SofLive = 1U;
            break;
    }
    UsbLink.LastFrm = frm;
}

static void UsbPortBits(uint8_t *ccs, uint8_t *pe)
{
    uint32_t psc;

    psc = USB1->PORTSC1;
    *ccs = 0U;
    *pe = 0U;
    if ((psc & USB_PORTSC1_CCS_MASK) != 0U)
    {
        *ccs = 1U;
    }
    if ((psc & USB_PORTSC1_PE_MASK) != 0U)
    {
        *pe = 1U;
    }
}

static uint8_t UsbLinkDead(uint8_t ccs, uint8_t pe)
{
    uint8_t dead;

    dead = 0U;
    switch (UsbLink.GotSof)
    {
        case 0U:
            if (UsbLink.SameCnt >= USB_SOF_WAIT_N)
            {
                dead = 1U;
            }
            break;
        default:
            if (UsbLink.SameCnt >= USB_SOF_DEAD_N)
            {
                dead = 1U;
            }
            if ((ccs == 0U) && (pe == 0U) && (UsbLink.SameCnt >= 2U))
            {
                dead = 1U;
            }
            break;
    }
    return dead;
}

static void UsbDoUnplug(void)
{
    UsbLink.Enumed = 0U;
    UsbLink.SofLive = 0U;
    UsbLink.GotSof = 0U;
    UsbLink.SameCnt = 0U;
    UsbLink.RstLog = 0U;
    g_msc.attach = 0U;
    g_msc.currentConfiguration = 0U;
    MscHoldSd(0U);
    FatFs_GiveFs();
    rt_kprintf("USB unplug: SOF stop, FatFS remount\r\n");
}

static void UsbLinkPoll(void)
{
    uint16_t frm;
    uint8_t ccs;
    uint8_t pe;
    uint8_t dead;

    frm = 0U;
    ccs = 0U;
    pe = 0U;
    dead = 0U;
    switch (UsbLink.Enumed)
    {
        case 0U:
            break;
        default:
            frm = (uint16_t)(USB1->FRINDEX & USB_FRINDEX_FRINDEX_MASK);
            UsbPortBits(&ccs, &pe);
            UsbFrmUpd(frm);
            dead = UsbLinkDead(ccs, pe);
            break;
    }
    switch (dead)
    {
        case 1U:
            UsbDoUnplug();
            break;
        default:
            break;
    }
}

static void UsbLinkTask(void *p)
{
    uint8_t work;

    (void)p;
    while (1)
    {
        rt_thread_mdelay(USB_SOF_POLL_MS);
        work = 0U;
        if (UsbLink.ReqUmount != 0U)
        {
            work = 1U;
        }
        if (UsbLink.ReqMount != 0U)
        {
            work = 2U;
        }
        switch (work)
        {
            case 1U:
                UsbLink.ReqUmount = 0U;
                FatFs_GiveUsb();
                break;
            case 2U:
                UsbLink.ReqMount = 0U;
                UsbDoUnplug();
                break;
            default:
                break;
        }
        UsbLinkPoll();
    }
}

static rt_err_t SdLock(void)
{
    rt_err_t rc;

    rc = RT_EOK;
    if (sd_access_mutex != RT_NULL)
    {
        rc = rt_mutex_take(sd_access_mutex, RT_WAITING_FOREVER);
    }
    return rc;
}

static void SdUnlock(void)
{
    if (sd_access_mutex != RT_NULL)
    {
        (void)rt_mutex_release(sd_access_mutex);
    }
}

static status_t SdOneTry(uint8_t wr, uint8_t *buf, uint32_t off, uint32_t n)
{
    status_t rc;

    rc = kStatus_Fail;
    switch (wr)
    {
        case 0U:
            rc = SD_ReadBlocks(usbDeviceMscCard, buf, off, n);
            break;
        default:
            rc = SD_WriteBlocks(usbDeviceMscCard, buf, off, n);
            break;
    }
    return rc;
}

static status_t SdBlkXfer(uint8_t wr, uint8_t *buf, uint32_t off, uint32_t n)
{
    status_t rc;

    rc = kStatus_Fail;
    UsbLink.SofLive = 1U;
    UsbLink.SameCnt = 0U;
    if (SdLock() == RT_EOK)
    {
        rc = SdOneTry(wr, buf, off, n);
        SdUnlock();
    }
    return rc;
}

static void MscLogRd(uint32_t off, uint32_t sz, status_t rc)
{
    static uint8_t s_n = 0U;

    if (s_n < 8U)
    {
        s_n++;
        rt_kprintf("MSC RD off=%u sz=%u ret=%d hold=%u blk=%u\r\n",
                   (unsigned)off,
                   (unsigned)sz,
                   (int)rc,
                   (unsigned)g_msc.SdHold,
                   (unsigned)((usbDeviceMscCard != NULL) ? usbDeviceMscCard->blockCount : 0U));
    }
}

void USB_OTG1_IRQHandler(void)
{
    USB_DeviceEhciIsrFunction(g_msc.deviceHandle);
    __DSB();
}

void USB_OTG2_IRQHandler(void)
{
    USB_DeviceEhciIsrFunction(g_msc.deviceHandle);
    __DSB();
}

void USB_DeviceClockInit(void)
{
    usb_phy_config_struct_t phyConfig = {
        BOARD_USB_PHY_D_CAL,
        BOARD_USB_PHY_TXCAL45DP,
        BOARD_USB_PHY_TXCAL45DM,
    };
    if (CONTROLLER_ID == kUSB_ControllerEhci0)
    {
        CLOCK_EnableUsbhs0PhyPllClock(kCLOCK_Usbphy480M, 480000000U);
        CLOCK_EnableUsbhs0Clock(kCLOCK_Usb480M, 480000000U);
    }
    else
    {
        CLOCK_EnableUsbhs1PhyPllClock(kCLOCK_Usbphy480M, 480000000U);
        CLOCK_EnableUsbhs1Clock(kCLOCK_Usb480M, 480000000U);
    }
    USB_EhciPhyInit(CONTROLLER_ID, BOARD_XTAL0_CLK_HZ, &phyConfig);
}


void USB_DeviceIsrEnable(void)
{
    uint8_t irqNumber;

    uint8_t usbDeviceEhciIrq[] = USBHS_IRQS;
    irqNumber                  = usbDeviceEhciIrq[CONTROLLER_ID - kUSB_ControllerEhci0];

    /* Install isr, set priority, and enable IRQ. */
    NVIC_SetPriority((IRQn_Type)irqNumber, USB_DEVICE_INTERRUPT_PRIORITY);
    EnableIRQ((IRQn_Type)irqNumber);
}


#if USB_DEVICE_CONFIG_USE_TASK
void USB_DeviceTaskFn(void *deviceHandle)
{
    USB_DeviceEhciTaskFunction(deviceHandle);
}
#endif

/*!
 * @brief device msc card init function.
 *
 * This function initialize the card.
 * @return kStatus_USB_Success or error.
 */
uint8_t USB_DeviceMscCardInit(void)
{
    usb_status_t error = kStatus_USB_Success;

    /* Reuse the same sd_card_t that FATFS already initialized.
     * fatfs_init() calls SD_HostInit + SD_CardInit on g_sd (fsl_sd_disk.c).
     * Using the shared handle avoids re-initializing the host controller
     * and keeps card parameters consistent between both paths. */
    usbDeviceMscCard = &g_sd;

#if defined(__GIC_PRIO_BITS)
    GIC_SetPriority(SD_HOST_IRQ, (USB_DEVICE_INTERRUPT_PRIORITY - 1U));
#else
    NVIC_SetPriority(SD_HOST_IRQ, (USB_DEVICE_INTERRUPT_PRIORITY - 1U));
#endif

    if ((g_sd.isHostReady == 0U) || (g_sd.blockCount == 0U))
    {
        /* FATFS 未就绪时由 MSC 自行初始化 */
        g_sd.host.base = SD_HOST_BASEADDR;
        g_sd.host.sourceClock_Hz = SD_HOST_CLK_FREQ;
        if (SD_Init(&g_sd) != kStatus_Success)
        {
            rt_kprintf("\n SD card init failed \n");
            error = kStatus_USB_Error;
        }
    }
    else
    {
        rt_kprintf("MSC reuse FatFS SD: blocks=%u\r\n",
                   (unsigned)g_sd.blockCount);
    }

    return error;
}
void USB_DeviceMscApp(void)
{
    /*TO DO*/
    /*add user code*/
    return;
}
#if (defined(USB_DEVICE_MSC_USE_WRITE_TASK) && (USB_DEVICE_MSC_USE_WRITE_TASK > 0))
/*!
 * @brief device msc write task function.
 *
 * This function write data to the sdcard.
 * @param handle          The write task parameter.
 */
ALIGN(RT_ALIGN_SIZE)
static char thread9_stack[2048];
void USB_DeviceMscWriteTask(void *Handle)
{
    uint32_t writeInformationa[3];
    status_t errorCode;
    while (1)
    {
        rt_mq_recv(g_writeTaskHandle, &writeInformationa, sizeof(writeInformationa), RT_WAITING_FOREVER);
        errorCode = SdBlkXfer(1U,
                              (uint8_t *)writeInformationa[0],
                              writeInformationa[1],
                              writeInformationa[2] >> USB_DEVICE_SDCARD_BLOCK_SIZE_POWER);
        if (kStatus_Success != errorCode)
        {
            g_msc.read_write_error = 1;
            rt_kprintf(
                "Write error, error = 0xx%x \t Please check write request buffer size(must be less than 128 "
                "sectors)\r\n",
                errorCode);
        }
        rt_mq_send(g_writeBufferHandle, &writeInformationa[0], sizeof(writeInformationa[0]));
        rt_thread_mdelay(5);
    }
}

#endif
/*!
 * @brief device msc callback function.
 *
 * This function handle the disk class specified event.
 * @param handle          The USB class  handle.
 * @param event           The USB device event type.
 * @param param           The parameter of the class specific event.
 * @return kStatus_USB_Success or error.
 */
usb_status_t USB_DeviceMscCallback(class_handle_t handle, uint32_t event, void *param)
{
    usb_status_t error = kStatus_USB_Success;
    status_t errorCode = kStatus_Success;
    usb_device_lba_information_struct_t *lbaInformation;
    usb_device_lba_app_struct_t *lba;
    usb_device_ufi_app_struct_t *ufi;

#if (defined(USB_DEVICE_MSC_USE_WRITE_TASK) && (USB_DEVICE_MSC_USE_WRITE_TASK > 0))
    uint32_t writeInformation[3];
    uint32_t tempbuffer;
#endif
    switch (event)
    {
        case kUSB_DeviceMscEventReadResponse:
            lba = (usb_device_lba_app_struct_t *)param;
            break;
        case kUSB_DeviceMscEventWriteResponse:
            lba = (usb_device_lba_app_struct_t *)param;
/*write the data to sd card*/
#if (defined(USB_DEVICE_MSC_USE_WRITE_TASK) && (USB_DEVICE_MSC_USE_WRITE_TASK > 0))
            writeInformation[0] = (uint32_t)lba->buffer;
            writeInformation[1] = lba->offset;
            writeInformation[2] = lba->size;
            if (0 == lba->size)
            {
                rt_mq_send(g_writeBufferHandle, &writeInformation[0], sizeof(writeInformation[0]));
            }
            else
            {
                rt_mq_send(g_writeTaskHandle, &writeInformation, sizeof(writeInformation));
            }
#else
            if (0 != lba->size)
            {
                errorCode = SdBlkXfer(1U,
                                      lba->buffer,
                                      lba->offset,
                                      lba->size >> USB_DEVICE_SDCARD_BLOCK_SIZE_POWER);
                if (kStatus_Success != errorCode)
                {
                    g_msc.read_write_error = 1;
                    rt_kprintf(
                        "Write error, error = 0x%x \t Please check write request buffer size(must be less than 128 "
                        "sectors)\r\n",
                        errorCode);
                }
            }
#endif
            break;
        case kUSB_DeviceMscEventWriteRequest:
            lba = (usb_device_lba_app_struct_t *)param;
/*get a buffer to store the data from host*/
#if (defined(USB_DEVICE_MSC_USE_WRITE_TASK) && (USB_DEVICE_MSC_USE_WRITE_TASK > 0))

            rt_mq_recv(g_writeBufferHandle, (void *)&tempbuffer, sizeof(uint8_t*), RT_WAITING_FOREVER);
            lba->buffer = (uint8_t *)tempbuffer;
#else
            lba->buffer = (uint8_t *)&g_mscWriteRequestBuffer[0];
#endif
            break;
        case kUSB_DeviceMscEventReadRequest:
            lba = (usb_device_lba_app_struct_t *)param;
            lba->buffer = (uint8_t *)&g_mscReadRequestBuffer[0];

            errorCode = SdBlkXfer(0U,
                                  lba->buffer,
                                  lba->offset,
                                  lba->size >> USB_DEVICE_SDCARD_BLOCK_SIZE_POWER);
            MscLogRd(lba->offset, lba->size, errorCode);
            if (kStatus_Success != errorCode)
            {
                g_msc.read_write_error = 1;
                rt_kprintf(
                    "Read error, error = 0x%x \t Please check read request buffer size(must be less than 128 "
                    "sectors)\r\n",
                    errorCode);
            }
            break;
        case kUSB_DeviceMscEventGetLbaInformation:
            lbaInformation = (usb_device_lba_information_struct_t *)param;
            lbaInformation->logicalUnitNumberSupported = LOGICAL_UNIT_SUPPORTED;
            lbaInformation->logicalUnitInformations[0].lengthOfEachLba = usbDeviceMscCard->blockSize;
            lbaInformation->logicalUnitInformations[0].totalLbaNumberSupports = usbDeviceMscCard->blockCount;
            lbaInformation->logicalUnitInformations[0].bulkInBufferSize = USB_DEVICE_MSC_READ_BUFF_SIZE;
            lbaInformation->logicalUnitInformations[0].bulkOutBufferSize = USB_DEVICE_MSC_WRITE_BUFF_SIZE;
            rt_kprintf("MSC LBA size=%u count=%u\r\n",
                       (unsigned)usbDeviceMscCard->blockSize,
                       (unsigned)usbDeviceMscCard->blockCount);
            break;
        case kUSB_DeviceMscEventTestUnitReady:
            /*change the test unit ready command's sense data if need, be careful to modify*/
            ufi = (usb_device_ufi_app_struct_t *)param;
            break;
        case kUSB_DeviceMscEventInquiry:
            ufi = (usb_device_ufi_app_struct_t *)param;
            ufi->size = sizeof(usb_device_inquiry_data_fromat_struct_t);
            ufi->buffer = (uint8_t *)&g_InquiryInfo;
            break;
        case kUSB_DeviceMscEventModeSense:
            ufi = (usb_device_ufi_app_struct_t *)param;
            ufi->size = sizeof(usb_device_mode_parameters_header_struct_t);
            ufi->buffer = (uint8_t *)&g_ModeParametersHeader;
            break;
        case kUSB_DeviceMscEventModeSelect:
            break;
        case kUSB_DeviceMscEventModeSelectResponse:
            ufi = (usb_device_ufi_app_struct_t *)param;
            break;
        case kUSB_DeviceMscEventFormatComplete:
            break;
        case kUSB_DeviceMscEventRemovalRequest:
            break;
        default:
            break;
    }
    return error;
}
/*!
 * @brief device callback function.
 *
 * This function handle the usb standard event. more information, please refer to usb spec chapter 9.
 * @param handle          The USB device handle.
 * @param event           The USB device event type.
 * @param param           The parameter of the device specific request.
 * @return  A USB error code or kStatus_USB_Success..
 */
usb_status_t USB_DeviceCallback(usb_device_handle handle, uint32_t event, void *param)
{
    usb_status_t error = kStatus_USB_Error;
    uint16_t *temp16 = (uint16_t *)param;
    uint8_t *temp8 = (uint8_t *)param;
    switch (event)
    {
        case kUSB_DeviceEventBusReset:
        {
            UsbOnReset();
            error = kStatus_USB_Success;
#if (defined(USB_DEVICE_CONFIG_EHCI) && (USB_DEVICE_CONFIG_EHCI > 0U)) || \
    (defined(USB_DEVICE_CONFIG_LPCIP3511HS) && (USB_DEVICE_CONFIG_LPCIP3511HS > 0U))
            /* Get USB speed to configure the device, including max packet size and interval of the endpoints. */
            if (kStatus_USB_Success == USB_DeviceClassGetSpeed(CONTROLLER_ID, &g_msc.speed))
            {
                USB_DeviceSetSpeed(handle, g_msc.speed);
            }
#endif
        }
        break;
        case kUSB_DeviceEventSetConfiguration:
            UsbOnConfig(*temp8);
            error = kStatus_USB_Success;
            break;
        case kUSB_DeviceEventAttach:
            error = kStatus_USB_Success;
            break;
        case kUSB_DeviceEventDetach:
            UsbOnDetach();
            error = kStatus_USB_Success;
            break;
        case kUSB_DeviceEventSetInterface:
            if (g_msc.attach)
            {
                uint8_t interface = (uint8_t)((*temp16 & 0xFF00U) >> 0x08U);
                uint8_t alternateSetting = (uint8_t)(*temp16 & 0x00FFU);
                if (interface < USB_MSC_INTERFACE_COUNT)
                {
                    g_msc.currentInterfaceAlternateSetting[interface] = alternateSetting;
                }
            }
            break;
        case kUSB_DeviceEventGetConfiguration:
            if (param)
            {
                *temp8 = g_msc.currentConfiguration;
                error = kStatus_USB_Success;
            }
            break;
        case kUSB_DeviceEventGetInterface:
            if (param)
            {
                uint8_t interface = (uint8_t)((*temp16 & 0xFF00U) >> 0x08U);
                if (interface < USB_INTERFACE_COUNT)
                {
                    *temp16 = (*temp16 & 0xFF00U) | g_msc.currentInterfaceAlternateSetting[interface];
                    error = kStatus_USB_Success;
                }
                else
                {
                    error = kStatus_USB_InvalidRequest;
                }
            }
            break;
        case kUSB_DeviceEventGetDeviceDescriptor:
            if (param)
            {
                error = USB_DeviceGetDeviceDescriptor(handle, (usb_device_get_device_descriptor_struct_t *)param);
            }
            break;
        case kUSB_DeviceEventGetConfigurationDescriptor:
            if (param)
            {
                error = USB_DeviceGetConfigurationDescriptor(handle,
                                                             (usb_device_get_configuration_descriptor_struct_t *)param);
            }
            break;
#if (defined(USB_DEVICE_CONFIG_CV_TEST) && (USB_DEVICE_CONFIG_CV_TEST > 0U))
        case kUSB_DeviceEventGetDeviceQualifierDescriptor:
            if (param)
            {
                /* Get Qualifier descriptor request */
                error = USB_DeviceGetDeviceQualifierDescriptor(
                    handle, (usb_device_get_device_qualifier_descriptor_struct_t *)param);
            }
            break;
#endif
        case kUSB_DeviceEventGetStringDescriptor:
            if (param)
            {
                error = USB_DeviceGetStringDescriptor(handle, (usb_device_get_string_descriptor_struct_t *)param);
            }
            break;
        default:
            break;
    }
    return error;
}
/* USB device class information */
usb_device_class_config_struct_t msc_config[1] = {{
    USB_DeviceMscCallback, 0, &g_UsbDeviceMscConfig,
}};
/* USB device class configuration information */
usb_device_class_config_list_struct_t msc_config_list = {
    msc_config, USB_DeviceCallback, 1,
};

void USB_DeviceMscAppTask(void)
{
    if (g_msc.read_write_error)
    {
        return;
    }
    USB_DeviceMscApp();
}
/*!
 * @brief device application init function.
 *
 * This function init the usb stack and sdhc driver.
 *
 * @return None.
 */
int USB_DeviceApplicationInit(void)
{
    USB_DeviceClockInit();
#if (defined(FSL_FEATURE_SOC_SYSMPU_COUNT) && (FSL_FEATURE_SOC_SYSMPU_COUNT > 0U))
    SYSMPU_Enable(SYSMPU, 0);
#endif /* FSL_FEATURE_SOC_SYSMPU_COUNT */

    rt_kprintf("Please insert SD card\r\n");

    if (kStatus_USB_Success != USB_DeviceMscCardInit())
    {
        rt_kprintf("Card init failed\r\n");
        return -1;
    }

#if (defined(USB_DEVICE_MSC_USE_WRITE_TASK) && (USB_DEVICE_MSC_USE_WRITE_TASK > 0))

    g_writeBufferHandle = rt_mq_create("g_writebuffhandle", sizeof(uint32_t *), USB_DEVICE_MSC_WRITE_BUFF_NUM, RT_IPC_FLAG_FIFO);
    for (int i = 0; i < USB_DEVICE_MSC_WRITE_BUFF_NUM; i++)
    {
        uint8_t *bufferAddress = (uint8_t *)&g_mscWriteRequestBuffer[i][0];
        rt_mq_send(g_writeBufferHandle, &bufferAddress, sizeof(bufferAddress));
    }
    g_writeTaskHandle = rt_mq_create("g_writeTaskHandle", sizeof(usb_device_lba_app_struct_t), USB_DEVICE_MSC_WRITE_BUFF_NUM, RT_IPC_FLAG_FIFO);
#endif
    g_msc.speed = USB_SPEED_LOW;
    g_msc.attach = 0;
    g_msc.SdHold = 0U;
    g_msc.read_write_error = 0U;
    g_msc.mscHandle = (class_handle_t)NULL;
    g_msc.deviceHandle = NULL;
    (void)rt_memset(&UsbLink, 0, sizeof(UsbLink));
    if (kStatus_USB_Success != USB_DeviceClassInit(CONTROLLER_ID, &msc_config_list, &g_msc.deviceHandle))
    {
        rt_kprintf("USB device init failed\r\n");
    }
    else
    {
        rt_kprintf("USB device mass storage ready\r\n");
        g_msc.mscHandle = msc_config_list.config->classHandle;
    }

    USB_DeviceIsrEnable();

    USB_DeviceRun(g_msc.deviceHandle);
    return 0;
}

#if USB_DEVICE_CONFIG_USE_TASK
ALIGN(RT_ALIGN_SIZE)
static char thread8_stack[4096];
static struct rt_thread thread8;
void USB_DeviceTask(void *handle)
{
    while (1)
    {
        USB_DeviceTaskFn(handle);
    }
}
#endif

void APP_task(void *handle)
{
    if (USB_DeviceApplicationInit() != -1)
    {
        set_sd_sta(1);
#if USB_DEVICE_CONFIG_USE_TASK
        if (g_msc.deviceHandle)
        {
            rt_thread_init(&thread8,
                           "usb device task",
                           USB_DeviceTask,
                           g_msc.deviceHandle,
                           &thread8_stack[0],
                           sizeof(thread8_stack), 15, 20);
            rt_thread_startup(&thread8);
            rt_thread_init(&UsbLinkThd,
                           "usb-link",
                           UsbLinkTask,
                           RT_NULL,
                           &UsbLinkStk[0],
                           sizeof(UsbLinkStk), 20, 20);
            rt_thread_startup(&UsbLinkThd);
        }
#endif
#if (defined(USB_DEVICE_MSC_USE_WRITE_TASK) && (USB_DEVICE_MSC_USE_WRITE_TASK > 0))
        rt_thread_init(&g_usbWriteTaskHandle,
                       "write task",
                       USB_DeviceMscWriteTask,
                       NULL,
                       &thread9_stack[0],
                       sizeof(thread9_stack), 4, 50);
        rt_thread_startup(&g_usbWriteTaskHandle);
#endif
    }
    else
    {
        set_sd_sta(-1);
    }
}

void usb_msc(void)
{
    rt_kprintf("usb_msc task init...\n");
    APP_task(RT_NULL);
}
