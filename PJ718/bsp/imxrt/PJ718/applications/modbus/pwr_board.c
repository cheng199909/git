#include <rtthread.h>
#include "drv_uart.h"
#include "fsl_lpuart.h"
#include "agile_modbus.h"
#include <string.h>

#if 0

#define PWR_BRD_SLAVE_ADDR  1

#define PWR_REG_VER         0
#define PWR_REG_VOL         1
#define PWR_REG_VOLATAGE    2
 



#define UART_NAME       "uart3"      /* 串口设备名称 */
/* 用于接收消息的信号量 */
static struct rt_semaphore rx_sem;
//static rt_thread_t thread_rx = RT_NULL;
static rt_thread_t thread_tx = RT_NULL;
static rt_device_t serial;


/* 接收数据回调函数 */
static rt_err_t uart_input(rt_device_t dev, rt_size_t size)
{
    /* 串口接收到数据后产生中断，调用此回调函数，然后发送接收信号量 */
    rt_sem_release(&rx_sem);
    return RT_EOK;
}

int rs485_send(uint8_t *buf, int len)
{
    rt_pin_write(RS4851_TX_RX_EN_PIN,UART_4851_SEND);
    rt_device_write(serial, 0, buf, len);
    rt_thread_mdelay(2);    
    rt_pin_write(RS4851_TX_RX_EN_PIN,UART_4851_REV);
    return len;
}

int rs485_receive(uint8_t *buf, int bufsz, int timeout, int bytes_timeout)
{
    int len = 0;
    while(1)
    {
			  rt_sem_control(&rx_sem, RT_IPC_CMD_RESET, RT_NULL);
        int rc = rt_device_read(serial, 0, buf + len, bufsz);
        if(rc > 0)
        {
            timeout = bytes_timeout;
            len += rc;
            bufsz -= rc;
            if(bufsz == 0)
                break;
            continue;
        }

        if(rt_sem_take(&rx_sem, rt_tick_from_millisecond(timeout)) != RT_EOK)
            break;
        timeout = bytes_timeout;
    }
    return len;
}



static void get_pwr_brd_data(agile_modbus_t *ctx, int addr, int nb,uint16_t *res)
{
	      uint16_t hold_register[10]; 
		    int send_len = agile_modbus_serialize_read_registers(ctx,addr,nb);
        rs485_send(ctx->send_buf, send_len);
        int read_len = rs485_receive(ctx->read_buf, ctx->read_bufsz, 50,5);
			  #if 0
        for(i=0;i<read_len;i++)
	      rt_kprintf("%x ",ctx->read_buf[i]);
	      #endif
        if (read_len == 0)
        {
            rt_kprintf("pwwr Receive timeout.\n");
        }
        //rt_kprintf("read_len:%d\n", read_len);
        int rc = agile_modbus_deserialize_read_registers(ctx, read_len, hold_register);
        if (rc < 0)
        {
            rt_kprintf("pwwr  Receive failed.\n");
            if (rc != -1)
                rt_kprintf("Error code:%d", -128 - rc);
				}
				#if 0
				for (int i = 0; i < 2; i++)
				{
				   rt_kprintf("Register [%d]: %x\n", i, hold_register[i]);
				}
				#endif
				if(rc>0)
				{
						switch(addr)
						{
								case PWR_REG_VOL:
										 *res = hold_register[0];
										 break;
								default: break;
						}
				}
}


static void power_thread_entry(void *parameter)
{
	  uint8_t ctx_send_buf[AGILE_MODBUS_MAX_ADU_LENGTH];
    uint8_t ctx_read_buf[AGILE_MODBUS_MAX_ADU_LENGTH];
    uint16_t hold_register[10];
     
    agile_modbus_rtu_t ctx_rtu;
    agile_modbus_t *ctx = &ctx_rtu._ctx;
    agile_modbus_rtu_init(&ctx_rtu, ctx_send_buf, sizeof(ctx_send_buf), ctx_read_buf, sizeof(ctx_read_buf));
    agile_modbus_set_slave(ctx,PWR_BRD_SLAVE_ADDR);
    while (1)
    {
         get_pwr_brd_data(ctx,PWR_REG_VOL,1,&hold_register[0]);
        //for (int i = 0; i < 1; i++)
        //rt_kprintf("power: %d%\n", hold_register[0]);
        rt_thread_mdelay(1000);
    }
}




int battery_task(void)
{
    rt_err_t ret = RT_EOK;
	  rt_pin_mode(RS4851_TX_RX_EN_PIN,PIN_MODE_OUTPUT);
	  rt_pin_write(RS4851_TX_RX_EN_PIN,UART_4851_REV);
    /* 查找串口设备 */
    serial = rt_device_find(UART_NAME);
    if (!serial)
    {
        rt_kprintf("find %s failed!\n", UART_NAME);
        while(1){rt_thread_mdelay(700);};
    }
		else
		{
				rt_kprintf("Found %s!\n",UART_NAME);
		}
    /* 初始化信号量 */
    rt_sem_init(&rx_sem, "rx_sem", 0, RT_IPC_FLAG_FIFO);
    /* 以读写及中断接收方式打开串口设备 */
    rt_device_open(serial, RT_DEVICE_OFLAG_RDWR | RT_DEVICE_FLAG_INT_RX);
    /* 设置接收回调函数 */
    rt_device_set_rx_indicate(serial, uart_input);
		
		/* 创建 serial 任务 */
	  thread_tx = rt_thread_create("power", power_thread_entry, RT_NULL, 2048,0, 500);
    /* 创建成功则启动线程 */
    if (thread_tx != RT_NULL)
    {
        rt_thread_startup(thread_tx);
    }
    else
    {
        ret = RT_ERROR;
    }
    return ret;
}
 
#endif