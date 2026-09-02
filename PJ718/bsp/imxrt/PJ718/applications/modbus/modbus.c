#include "modbus.h"
#include "drv_uart.h"
#include "fsl_lpuart.h"
#include "agile_modbus.h"
#include <string.h>
#include <stdio.h>


#define PWR_BRD_SLAVE_ADDR       1
#define PWR_REG_VER              0
#define PWR_REG_VOL              1
#define PWR_REG_VOLATAGE         2
#define DEWPOINT_UART_NAME       "uart6"      /* 串口设备名称*/

/* 变量定义 */
ALIGN(RT_ALIGN_SIZE)
static char thread_485_stack[2048];
static struct rt_thread thread_485;
static dmt143_data_t dmt143_res;
static power_t pwr_sta;
static struct rt_semaphore rx_sem;
static rt_device_t serial;
static uint8_t DMT143_slave_addr = 2;
static uint8_t power_board_slave_addr = 1;

rt_thread_t get_modbus_thread(void)
{
		return &thread_485;
}	
 
//设置DMT143从机地址
void set_DMT143_slave_addr(uint8_t addr)
{
		DMT143_slave_addr = addr;
}


//设置电源板从机地址
void set_powerboard_slave_addr(uint8_t addr)
{
		power_board_slave_addr = addr;
}


//获取DMT143从机地址
uint8_t get_DMT143_slave_addr(void)
{
		return DMT143_slave_addr;
}


//获取电源板从机地址
uint8_t get_powerboard_slave_addr(void)
{
		return power_board_slave_addr;
}

//modbus地址有效性判定（含传感器 248/F8）
uint8_t validate_modbus_addr(uint8_t addr)
{
		uint8_t res;

		res = 1U;
		switch (((addr > 0U) && (addr <= 248U)) ? 1U : 0U)
		{
				case 1U:
						res = 0U;
						break;
				default:
						break;
		}
		return res;
}

//获取电影电量及充电状态
uint8_t get_pwr_sta(void)
{
	  if(pwr_sta.pwr_sta>100)
			pwr_sta.pwr_sta = 0;
		return pwr_sta.pwr_sta;   
}

//获取充电状态
rt_bool_t get_charging_sta(void)
{
	  if(pwr_sta.pwr_sta>100)
			pwr_sta.charging_sta = RT_FALSE;
		return pwr_sta.charging_sta ; 
}

//获取常压露点露点
float get_dft(void)
{
		return dmt143_res.dft;
}

//获取带压露点
float get_dfat(void)
{
		return dmt143_res.dfat;
}

//获取H2O PPMV
int get_h2o(void)
{
		return dmt143_res.h2o;
}

//获取DMT143错误状态
int get_error_status(void)
{
		return dmt143_res.error_status;
}

//获取DMT143在线状态
int get_onlinestatus(void)
{
		return dmt143_res.online_status;
}

//获取DMT13错误码
int get_error_code(void)
{
		return dmt143_res.error_code;
}


/* 每收到一个字节产生一次中断并释放信号量通知任务接受 */
static rt_err_t uart_input(rt_device_t dev, rt_size_t size)
{
    rt_sem_release(&rx_sem);
    return RT_EOK;
}

/*485发送数据*/
static int rs485_send(uint8_t *buf, int len)
{
	  //使能发送状态
    rt_pin_write(RS4852_TX_RX_EN_PIN,UART_4852_SEND);
	  //发送数据
    rt_device_write(serial, 0, buf, len);
	  //使能接收数据前必须延时2ms，否则数据接收不到
    rt_thread_mdelay(2);    
	  //使能接收数据
    rt_pin_write(RS4852_TX_RX_EN_PIN,UART_4852_REV);
    return len;
}



//485数据接收
static int rs485_receive(uint8_t *buf, int bufsz, int timeout, int bytes_timeout)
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


//通用485数据解析
/*
@para :ctx  485句柄
       addr 寄存器地址
       nb 数据长度
       res DTM143 数据返回形参
       pwr_res 电源状态数据返回形参
*/
static void get_RS485_data(agile_modbus_t *ctx, int addr, int nb, dmt143_data_t *res, power_t *pwr_res)
{
        static int invalid_cnt = 0;
	      //int i=0;
	      int rs;
	      float h2o;
	      uint16_t hold_register[4]; 
		    int send_len = agile_modbus_serialize_read_registers(ctx,addr,nb);
        rs485_send(ctx->send_buf, send_len);
        int read_len = rs485_receive(ctx->read_buf, ctx->read_bufsz, 1000,10);
			  #if 0
        for(i=0;i<read_len;i++)
	      rt_kprintf("%x ",ctx->read_buf[i]);
	      rt_kprintf("\n\n");
	      #endif
        if (read_len == 0)
        {
					  invalid_cnt++;
					  if(invalid_cnt>5)
						{
							  //rt_kprintf("no sensor\n");
							  invalid_cnt = 0;
								res->error_status = -1;
						    res->online_status = -1;
                res->error_code = -1;		
							  pwr_res->charging_sta = RT_FALSE;
                pwr_res->pwr_sta = 0x00;							
							  return;
						}	
        }
				rt_memset(hold_register,0,4);
        int rc = agile_modbus_deserialize_read_registers(ctx, read_len, hold_register);
				
        if (rc < 0)
        {
            //rt_kprintf("Receive failed.\n");
            if (rc != -1)
                rt_kprintf("Error code:%d", -128 - rc);
						return;
				}
				#if 0
				for (int i = 0; i < 2; i++)
				{
				   rt_kprintf("Register [%d]: %x\n", i, hold_register[i]);
				}
				#endif
				if(rc>0)
				{
					  invalid_cnt = 0;
						switch(addr)
						{
								case DMT143_REG_TDF:
										 rs = hold_register[1]<<16 | hold_register[0];
										 res->dft =  *(float*)&rs;
										 break;
								case DMT143_REG_RH:
										 rs = hold_register[1]<<16 | hold_register[0];
										 res->RH =  *(float*)&rs;
										 break;
								case DMT143_REG_TDFA:
										 rs = hold_register[1]<<16 | hold_register[0];
										 res->dfat =  *(float*)&rs;
										 break;
								case DMT143_REG_H2OPPM:
										 rs = hold_register[1]<<16 | hold_register[0];
										 h2o =  *(float*)&rs;
										 res->h2o = (int)h2o;
										 break;
								case ERROR_STATUS:
										 res->error_status = hold_register[0];
										 break;
								case ONLINE_STATUS:
										 res->online_status = hold_register[0];
										 break;
								case ERROR_CODE:
										 res->error_code = hold_register[1]<<16 | hold_register[0];
										 break;
								case PWR_REG_VOL:
									   pwr_res->pwr_sta =  (uint8_t)(hold_register[0]&0xff);
								     //rt_kprintf("pwr:%x\n",pwr_res->pwr_sta);
								     if((hold_register[0]>>8)&0x01)
												pwr_res->charging_sta = RT_TRUE;
										 else
											  pwr_res->charging_sta = RT_FALSE;
										 //rt_kprintf("pwr_res->charging_sta:%d\n",pwr_res->charging_sta);
								     break;
								default: 				
									   break;
						}
				}
}


/*modbus 任务*/
static void serial_thread_entry(void *parameter)
{ 
	  /*不支持运行时更改modbus地址，改完以后需要重启生效*/
	  //modbus从机地址临时变量
	  uint8_t dmt143_saddr = get_DMT143_slave_addr();
	  uint8_t pwr_saddr = get_powerboard_slave_addr();
	  //初始化DMT143状态
	  dmt143_res.error_code = -1;
	  dmt143_res.error_status = -1;
	  dmt143_res.online_status = -1;
	  //初始化电源指示状态
	  pwr_sta.charging_sta = RT_FALSE;
	  pwr_sta.pwr_sta = 0x00;
	  /*电源板Modbus modbus资源*/
	  uint8_t ctx_send_buf_pwr_brd[32];
    uint8_t ctx_read_buf_pwr_brd[32];
     
	  agile_modbus_rtu_t ctx_rtu_pwr_brd;
    agile_modbus_t *ctx_pwr_brd = &ctx_rtu_pwr_brd._ctx;
    agile_modbus_rtu_init(&ctx_rtu_pwr_brd, ctx_send_buf_pwr_brd, sizeof(ctx_send_buf_pwr_brd), ctx_read_buf_pwr_brd, sizeof(ctx_read_buf_pwr_brd));
    agile_modbus_set_slave(ctx_pwr_brd,pwr_saddr);
	  
	  /*DMT143 modbus 资源*/
	  uint8_t ctx_send_buf_dmt143[32];
    uint8_t ctx_read_buf_dmt143[32];
 
		//定义modbus句柄
    agile_modbus_rtu_t ctx_rtu_dmt143;
    agile_modbus_t *ctx_dmt143 = &ctx_rtu_dmt143._ctx;
    //DMT143 modbus句柄初始化
		agile_modbus_rtu_init(&ctx_rtu_dmt143, ctx_send_buf_dmt143, sizeof(ctx_send_buf_dmt143), ctx_read_buf_dmt143, sizeof(ctx_read_buf_dmt143));
    //DMT143 从机地址设置
		agile_modbus_set_slave(ctx_dmt143, dmt143_saddr);   
    while (1)
    {
			  //获取电池电量状态
			  get_RS485_data(ctx_pwr_brd,PWR_REG_VOL,1,RT_NULL,&pwr_sta);
			  rt_thread_mdelay(100);
			  //获取DMT143错误状态
			  get_RS485_data(ctx_dmt143,ERROR_STATUS,NBTYES-1,&dmt143_res,RT_NULL);	
			  rt_thread_mdelay(100);
			  //获取DMT143在线状态
			  get_RS485_data(ctx_dmt143,ONLINE_STATUS,NBTYES-1,&dmt143_res,RT_NULL);	
			  rt_thread_mdelay(100);
			  //获取DMT143错误码
			  get_RS485_data(ctx_dmt143,ERROR_CODE,NBTYES,&dmt143_res,RT_NULL);	
			  rt_thread_mdelay(100);
			  //获取DMT143常压露点
			  get_RS485_data(ctx_dmt143,DMT143_REG_TDF,NBTYES,&dmt143_res,RT_NULL);
			  rt_thread_mdelay(100);
			  //获取DMT143带压露点
			  get_RS485_data(ctx_dmt143,DMT143_REG_TDFA,NBTYES,&dmt143_res,RT_NULL);
			  rt_thread_mdelay(100);
			  //获取DMT143 H2O PPMV
        get_RS485_data(ctx_dmt143,DMT143_REG_H2OPPM,NBTYES,&dmt143_res,RT_NULL);
			  rt_thread_mdelay(100);
 
        #if 0 
        rt_kprintf("\npower: %d%\n", hold_register[0]); 			
        rt_kprintf("ERROR_STATUS:%d\n",dmt143_res.error_status); 
			  rt_kprintf("ONLINE_STATUS:%d\n",dmt143_res.online_status);
			  rt_kprintf("ERROR_CODE:%d\n",dmt143_res.error_code);
			  rt_memset(buff,0,10);
			  sprintf(buff,"%.2f",dmt143_res.dft);
			  rt_kprintf("TDF:%s 'C\n",buff);
			  rt_memset(buff,0,10);
			  sprintf(buff,"%.2f",dmt143_res.dfat);
			  rt_kprintf("TDFA:%s 'C\n",buff);
			  rt_memset(buff,0,10);
			  sprintf(buff,"%d",dmt143_res.h2o);
			  rt_kprintf("H2OPPM:%s PPM\n",buff);	
        rt_kprintf("/**************************************/"); 
        #endif				
    }
}




#if 0
/*解析DMT143返回的字符串数据*/
static void extract_data(const char* src,const char* lookfor,const char* endby,char* data)
{
	  const char *temp = src;
    char* res	= NULL;
	  uint8_t j = 0;
		if(src&&lookfor&&endby&&data)
		{
			  res = strstr(temp,lookfor);
			  if(res)
				{
					  uint8_t i = 0;
					  i = strlen(lookfor);
					  while(res[i]!= endby[0])
					  {
							  data[j] = res[i];  
							  j++;
							  i++;
					  }
				}
		}
}

static void serial_thread_entry_tx(void *parameter)
{
	  rt_device_write(serial, 0, "#\n", 3);
    while (1)
    {
			  rt_pin_write(RS4852_TX_RX_EN_PIN,UART_4852_SEND);
        rt_device_write(serial, 0, "send 0\n", 8);
			  rt_thread_mdelay(5);
			  rt_pin_write(RS4852_TX_RX_EN_PIN,UART_4852_REV);
			  rt_thread_mdelay(1000);
    }
}


static void serial_thread_entry_rx(void *parameter)
{
    char rx_buf[64];
    rt_uint32_t i=0;
	  char res_dewpoint[10];
	  char res_dewpointP[10];
	  char res_H2O[10];
	  
	  rt_memset(rx_buf,0,64);
    while (1)
    {
        while (rt_device_read(serial, -1, &rx_buf[i], 1) != 1)
        {
            rt_sem_take(&rx_sem, RT_WAITING_FOREVER);
        }
				i++;
        if(strstr(rx_buf,"ppm"))
				{
					rt_memset(res_dewpoint,0,10);
	        rt_memset(res_dewpointP,0,10);
	        rt_memset(res_H2O,0,10);
					
					extract_data(rx_buf,"Tdf=","'",res_dewpoint);
					//rt_kprintf("dewpoint:%s\n",res_dewpoint);
					extract_data(rx_buf,"Tdfatm=","'",res_dewpointP);
					//rt_kprintf("res_dewpointP:%s\n",res_dewpointP);
					extract_data(rx_buf,"H2O=","p",res_H2O);
					
					//rt_kprintf("res_H2O:%s\n",res_H2O);
					res_dewp = (float)atof(res_dewpoint);
					res_dewPO = (float)atof(res_dewpointP);
					res_h2o = atoi(res_H2O);
//					rt_kprintf("DMT143:%s\n",rx_buf);
					rt_memset(rx_buf,0,64);
          //rt_kprintf("\n");
					i=0;
				}
    }
}
#endif



/*modbus 任务 --- 读取露点数据和电量数据*/
int DewPoint_task(void)
{
    rt_err_t ret = RT_EOK;
	  dmt143_res.dfat = 0.0f;
	  dmt143_res.dft = 0.0f;
	  dmt143_res.h2o = 0;
	  rt_pin_mode(RS4852_TX_RX_EN_PIN,PIN_MODE_OUTPUT);
	  rt_pin_write(RS4852_TX_RX_EN_PIN,UART_4852_REV);
    /* 查找串口设备 */
    serial = rt_device_find(DEWPOINT_UART_NAME);
    if (!serial)
    {
        rt_kprintf("find %s failed!\n", DEWPOINT_UART_NAME);
        while(1){rt_thread_mdelay(700);};
    }
		else
		{
				rt_kprintf("Found %s!\n",DEWPOINT_UART_NAME);
		}
    /* 初始化数据接收信号量 */
    rt_sem_init(&rx_sem, "rx_sem", 0, RT_IPC_FLAG_FIFO);
    /* 以读写和使能中断方式打开串口设备 */
    rt_device_open(serial, RT_DEVICE_OFLAG_RDWR | RT_DEVICE_FLAG_INT_RX);
    /* 设置数据接收回调函数 */
    rt_device_set_rx_indicate(serial, uart_input);
		
		/* 创建 modbus 数据接收任务 */
		rt_thread_init(&thread_485,
                   "RS485",
                   serial_thread_entry,
                   RT_NULL,
                   &thread_485_stack[0],
                   sizeof(thread_485_stack),0, 100);
    rt_thread_startup(&thread_485);
	   
    return ret;
}
 
