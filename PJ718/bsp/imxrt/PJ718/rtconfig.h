#ifndef RT_CONFIG_H__
#define RT_CONFIG_H__

/* Automatically generated file; DO NOT EDIT. */
/* RT-Thread Configuration */

/* RT-Thread Kernel */

#define RT_NAME_MAX 16
#define RT_ALIGN_SIZE 4
#define RT_THREAD_PRIORITY_32
#define RT_THREAD_PRIORITY_MAX 32
#define RT_TICK_PER_SECOND 1000
#define RT_USING_OVERFLOW_CHECK
#define RT_USING_HOOK
#define RT_USING_IDLE_HOOK
#define RT_IDEL_HOOK_LIST_SIZE 4
#define IDLE_THREAD_STACK_SIZE 256
#define RT_DEBUG

/* Inter-Thread communication */
#define RT_USING_SEMAPHORE
#define RT_USING_MUTEX
#define RT_USING_EVENT
#define RT_USING_MAILBOX
#define RT_USING_MESSAGEQUEUE

/* Memory Management */
#define RT_USING_MEMPOOL
#define RT_USING_MEMHEAP
#define RT_USING_MEMHEAP_AS_HEAP
#define RT_USING_HEAP
/* Kernel Device Object */
#define RT_USING_DEVICE
#define RT_USING_CONSOLE
#define RT_USING_HWTIMER
#define BSP_USING_HWTIMER
#define BSP_USING_HWTIMER2
#define RT_CONSOLEBUF_SIZE 512
#define RT_CONSOLE_DEVICE_NAME "uart1"
#define RT_VER_NUM 0x40000
#define ARCH_ARM
#define ARCH_ARM_CORTEX_M
#define ARCH_ARM_CORTEX_FPU
#define ARCH_ARM_CORTEX_M7

/* RT-Thread Components */
#define RT_USING_COMPONENTS_INIT
#define RT_USING_USER_MAIN
//#define RT_MAIN_THREAD_STACK_SIZE 2048
#define RT_MAIN_THREAD_STACK_SIZE 1024
#define RT_MAIN_THREAD_PRIORITY 10
/* C++ features */


/* Command shell */
#define RT_USING_FINSH
#define FINSH_THREAD_NAME "tshell"
#define FINSH_USING_HISTORY
#define FINSH_HISTORY_LINES 5
#define FINSH_USING_SYMTAB
#define FINSH_USING_DESCRIPTION
#define FINSH_THREAD_PRIORITY 20
#define FINSH_THREAD_STACK_SIZE 1024
#define FINSH_CMD_SIZE 80
#define FINSH_USING_MSH
#define FINSH_USING_MSH_DEFAULT
#define FINSH_USING_MSH_ONLY
#define FINSH_ARG_MAX 10

/* Device virtual file system */
//#define RT_USING_DFS
//#define DFS_USING_WORKDIR
//#define DFS_FILESYSTEMS_MAX 2
//#define DFS_FILESYSTEM_TYPES_MAX 2
//#define DFS_FD_MAX 4
//#define RT_USING_DFS_ELMFAT

/* elm-chan's FatFs, Generic FAT Filesystem Module */
//#define RT_DFS_ELM_CODE_PAGE 437
//#define RT_DFS_ELM_WORD_ACCESS
//#define RT_DFS_ELM_USE_LFN_3
//#define RT_DFS_ELM_USE_LFN 3
//#define RT_DFS_ELM_MAX_LFN 255
//#define RT_DFS_ELM_DRIVES 2
//#define RT_DFS_ELM_MAX_SECTOR_SIZE 512
//#define RT_DFS_ELM_REENTRANT
//#define RT_USING_DFS_DEVFS

/* Device Drivers */
#define RT_USING_DEVICE_IPC
#define RT_PIPE_BUFSZ 512
#define RT_USING_SERIAL
#define RT_SERIAL_USING_DMA
#define RT_USING_CPUTIME
#define RT_USING_CPUTIME_CORTEXM
#define RT_USING_I2C
#define RT_USING_I2C_BITOPS
#define RT_USING_PIN
//#define RT_USING_RTC
#define RT_USING_RX8010_RTC

//#define RT_USING_SDIO
#define RT_SDIO_STACK_SIZE 512
#define RT_SDIO_THREAD_PRIORITY 15
#define RT_MMCSD_STACK_SIZE 1024
#define RT_MMCSD_THREAD_PREORITY 22
#define RT_MMCSD_MAX_PARTITION 16
//#define RT_USING_SPI

/* Using WiFi */


/* Using USB */


/* POSIX layer and C standard library */

#define RT_USING_LIBC
//#define RT_USING_PTHREADS
//#define RT_USING_POSIX

/* Network */

/* Socket abstraction layer */


/* light weight TCP/IP stack */
#if 0
#define RT_USING_LWIP
#define RT_USING_LWIP202
#define RT_LWIP_ICMP
#define RT_LWIP_DNS
#define RT_LWIP_DHCP
#define IP_SOF_BROADCAST 1
#define IP_SOF_BROADCAST_RECV 1

/* Static IPv4 Address */

#define RT_LWIP_IPADDR "192.168.1.30"
#define RT_LWIP_GWADDR "192.168.1.1"
#define RT_LWIP_MSKADDR "255.255.255.0"
#define RT_LWIP_UDP
#define RT_LWIP_TCP
#define RT_MEMP_NUM_NETCONN 8
#define RT_LWIP_PBUF_NUM 16
#define RT_LWIP_RAW_PCB_NUM 4
#define RT_LWIP_UDP_PCB_NUM 4
#define RT_LWIP_TCP_PCB_NUM 4
#define RT_LWIP_TCP_SEG_NUM 40
#define RT_LWIP_TCP_SND_BUF 8196
#define RT_LWIP_TCP_WND 8196
#define RT_LWIP_TCPTHREAD_PRIORITY 10
#define RT_LWIP_TCPTHREAD_MBOX_SIZE 8
#define RT_LWIP_TCPTHREAD_STACKSIZE 1024
#define RT_LWIP_ETHTHREAD_PRIORITY 12
#define RT_LWIP_ETHTHREAD_STACKSIZE 1024
#define RT_LWIP_ETHTHREAD_MBOX_SIZE 8
#define LWIP_NETIF_STATUS_CALLBACK 1
#define SO_REUSE 1
#define LWIP_SO_RCVTIMEO 1
#define LWIP_SO_SNDTIMEO 1
#define LWIP_SO_RCVBUF 1
#define LWIP_NETIF_LOOPBACK 0
#endif 
/* Modbus master and slave stack */


/* AT commands */


/* VBUS(Virtual Software BUS) */


/* Utilities */


/* ARM CMSIS */


/* RT-Thread online packages */

/* IoT - internet of things */


/* Wi-Fi */

/* Marvell WiFi */


/* Wiced WiFi */


/* IoT Cloud */


/* security packages */


/* language packages */


/* multimedia packages */


/* tools packages */


/* system packages */


/* peripheral libraries and drivers */


/* miscellaneous packages */
//#define RT_I2C_DEBUG

/* samples: kernel and components samples */

#define SOC_IMXRT1052
#define BOARD_USING_HYPERFLASH 0
#define BOARD_RT1050_EVK

/* RT1050 Bsp Config */
/* Select uart drivers */
#define BSP_USING_LPUART
#define BSP_USING_LPUART1
#define BSP_USING_LPUART2
//#define BSP_USING_LPUART3
//#define BSP_USING_LPUART5
#define BSP_USING_LPUART6
#define BSP_USING_LPUART8
//#define BSP_USING_DMA
/* UART2/UART6/UART8 DMA channel assignment */
//#define BSP_LPUART2_RX_USING_DMA
#define BSP_LPUART2_RX_DMA_CHANNEL  0
//#define BSP_LPUART6_RX_USING_DMA
#define BSP_LPUART6_RX_DMA_CHANNEL  2
//#define BSP_LPUART6_TX_USING_DMA
#define BSP_LPUART6_TX_DMA_CHANNEL  15
//#define BSP_LPUART8_RX_USING_DMA
#define BSP_LPUART8_RX_DMA_CHANNEL  1
/* Select spi bus and dev drivers */
//#define LPSPI_CLK_SOURCE_FROM_PLL3PFD1
//#define LPSPI_CLK_SOURCE 0
//#define LPSPI_CLK_SOURCE_DIVIDER 8
//#define RT_USING_SPI 
//#define RT_USING_SPIBUS4 
//#define LPSPI4_SCK_GPIO_2
//#define LPSPI4_SDO_GPIO_2
 
/* Select pwm driver */

#define BSP_USING_PWM
#define BSP_USING_PWM2
#define BSP_USING_PWM2_CH3

#define BSP_USING_PWM4
#define BSP_USING_PWM4_CH0

#define BSP_USING_PWM1
#define BSP_USING_PWM1_CH3

#define BSP_USING_PWM1
#define BSP_USING_PWM1_CH3


#define BSP_USING_PWM2
#define BSP_USING_PWM2_CH3
/* Select iic bus drivers */
#define RT_USING_HW_I2C3
#define RT_USING_HW_I2C1
#define HW_I2C1_BADURATE_100kHZ
#define HW_I2C3_BADURATE_100kHZ
#define RT_USING_ADC
#define RT_USING_PWM
#define RT_USING_WDT

#define RT_USING_SDRAM
//#define RT_USING_SDRAM_16M

//#define RT_USING_RTC_HP

#define PKG_USING_GUIENGINE

/* name length of RTGUI object */
#define RT_USING_GUIENGINE
#define RTGUI_NAME_MAX		12
#define RTGUI_USING_FONT16
#define RTGUI_USING_FONTHZ
#define RTGUI_USING_DFS_FILERW
#define RTGUI_USING_HZ_FILE
#define RTGUI_USING_SMALL_SIZE
#define RTGUI_USING_MOUSE_CURSOR
#define RTGUI_DEFAULT_FONT_SIZE   16

#endif
