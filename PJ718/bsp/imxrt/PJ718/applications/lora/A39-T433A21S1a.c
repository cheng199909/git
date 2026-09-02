/*
 * Change Logs:
 * Date           Author       Notes
 * 2021-12-08     Neo      first version
 */
#include "A39-T433A21S1a.h"
#include "public.h"
#include "./delay/core_delay.h"   


#define LORA_UART_NAME    "uart6"      /* ?????��????*/
rt_device_t serial_ir = RT_NULL;
static rt_sem_t rx_sem;
static rt_sem_t tx_sem;

 

rt_device_t get_lora_fd(void)
{
		return serial_ir;
}

/*
????????
*/
int lora_send_cmd(rt_device_t dev, void* data, int  len)
{
	  rt_size_t send_len = 0;
	  int wait_ms;

	  /* ����¾� TX ����źţ����⡰����ɡ������ֽڻ�û����ͷ��� */
	  if (tx_sem != RT_NULL)
	  {
			while (rt_sem_trytake(tx_sem) == RT_EOK)
			{
			}
	  }

    send_len = rt_device_write(dev, 0, (rt_uint8_t*)data, len);

    if ((tx_sem != RT_NULL) && (send_len > 0U))
    {
        /* 115200 �°��ֽڹ��㣬���� 50ms����� 300ms */
        wait_ms = 50 + (((int)send_len * 10 * 1000) / 115200);
        if (wait_ms > 300)
        {
            wait_ms = 300;
        }
        if (rt_sem_take(tx_sem, rt_tick_from_millisecond(wait_ms)) != RT_EOK)
        {
            rt_thread_mdelay((rt_int32_t)wait_ms);
        }
    }
    /* �� A39 ������������� */
    rt_thread_mdelay(40);
    return (int)send_len;
}


/* ?????????????????��??????????????????? */
/* DMA TX complete: release tx_sem */
static rt_err_t uart6_tx_done(rt_device_t dev, void *buffer)
{
    rt_sem_release(tx_sem);
    return RT_EOK;
}

static rt_err_t uart6_input(rt_device_t dev, rt_size_t size)
{
    rt_sem_release(rx_sem);
    return RT_EOK;
}

/*
???????
*/
int cmd_response(rt_device_t dev, struct _loramanager* lora_obj)
{

    int rc = 0;
    int bufsz = sizeof(lora_obj->data_buffer);
    int total_received = 0; // ??????????????????
    int timeout = lora_obj->bytes_timeout; // ????????????��????
    lora_obj->buffer_index = 0; // ??��???????? buffer_index
    while (bufsz > 0) // ????????????????
    {
        rt_sem_control(rx_sem, RT_IPC_CMD_RESET, RT_NULL); // ???????????????????
        rc = rt_device_read(dev, 0, lora_obj->data_buffer + total_received, bufsz);

        if (rc > 0)
        {
            total_received += rc;
            bufsz -= rc;
            timeout = lora_obj->bytes_timeout; // ??��???????????��?????
            continue;
        }
        else if (rc < 0)
        {
            // ??????????????????????????????????????????????
            rt_kprintf("Error reading from UART: %d\n", rc);
            break; // ??????????????
        }

        // ??????????????????
        if (rt_sem_take(rx_sem, rt_tick_from_millisecond(timeout)) != RT_EOK)
        {
            // ???????????
            break;
        }

        // ??????????????????????????????
    }

    lora_obj->buffer_index = total_received; //????lora_obj->buffer_index
    return total_received; // ??????????????????
		
}


LoraManager LoraMonitor =
                        {
                            .get_rssi = false,                       // ???RSSI???��      false
                            .get_data = false,                       // ?????????��      false
                            .buffer_index = 0,
                            .timeout = 200,
                            .bytes_timeout = 100,
                            .lora_default_config =
                                                 {
                                                    // ????? LoRa ????
                                                    .local_group_No = 0x10,			     // ???????
                                                    .local_addr = 0x10,				       // ??????
                                                    .target_group_No = 0x10,		     // ??????
                                                    .target_addr = 0x10,			       // ?????
                                                    .Channel = CH0,				           // ???
                                                    .Transmitting_Power = PWR_21dBm, // ???��??
                                                    .Air_Speed = AIR_SPEED_62_5K,	   // ????????
                                                    .Packet_length = 230,			       // ????????? ???230???
                                                    .working_mode = PASS_THROUGH,	   // ??????
                                                    .mode = CONFIG_MODE,			       // ?????
                                                    .connect_sta = 0,				         // ??????
                                                 },
                            .send_cmd = lora_send_cmd,
                            .cmd_response = cmd_response
                    };

/*
????6?????
*/
static void uart6_init(void)
{
	   rx_sem = rt_sem_create("uart6 rx_sem",0,RT_IPC_FLAG_FIFO);
	   tx_sem = rt_sem_create("uart6 tx_sem",0,RT_IPC_FLAG_FIFO);
	   if(tx_sem)
		 {
			rt_kprintf("uart6 tx_sem created!\n");
		 }
	   if(rx_sem)
		 {
				rt_kprintf("uart6 rx_sem created!\n");
		 }

		 /* ????????�� */
     serial_ir = rt_device_find(LORA_UART_NAME);
     if (!serial_ir)
     {
        rt_kprintf("find %s failed!\n", LORA_UART_NAME);
        /* 不死循环：避免堵死 main，导致 fatfs/usb 永远起不来 */
        return;
     }
		 else
		 {
				rt_kprintf("Found %s!\n",LORA_UART_NAME);
		 }

		 /* ???��??????��?????????�� */
     rt_device_open(serial_ir, RT_DEVICE_OFLAG_RDWR | RT_DEVICE_FLAG_INT_RX );
		 /* ????????????????? */
		 rt_device_set_rx_indicate(serial_ir,uart6_input); 
		 /* register TX complete callback for DMA TX */
		 rt_device_set_tx_complete(serial_ir, uart6_tx_done);
}


/*
?????? 			MD0  MD1 			??????????
??????????   0   0        ????????? 9600??8??n??1??????????????????��??????��???????????????????????????????
?????????   1   0        ?????��????????????????�k??????????????��????????????
?????????? 1   1        ?????????????????????????????????????????????????????????????��????�F??????
?????????? X   0        ???????????????????��???????��??????��????????????????????????????????????��??????????????????????????????��??????????
*/

void reconfig_uart_baudrate(rt_device_t dev,uint32_t baudrate)
{
			struct serial_configure new_cfg = RT_SERIAL_CONFIG_DEFAULT;
			uint8_t dummy[64];

			/* flush stale data from software RX ring buffer before switching */
			while (rt_device_read(dev, 0, dummy, sizeof(dummy)) > 0);

			new_cfg.baud_rate = baudrate;
			rt_device_control(dev, RT_DEVICE_CTRL_CONFIG, &new_cfg);

			/* flush garbage bytes received during baud rate transition */
			while (rt_device_read(dev, 0, dummy, sizeof(dummy)) > 0);
}


/*
???lora??????
*/
rt_bool_t is_lora_ready(uint32_t m_delay)
{
	  rt_bool_t status = RT_FALSE;
		while(m_delay--)
		{
				if(READ_AUX_STATUS!=0)
				{
					  status = RT_TRUE;
						break;
				}
				rt_thread_mdelay(1);
		}
		return status;
}


/*
lora ??????��???
@para  read_write  :READ??????,WRITE��????
@para  reg_addr    :????????
@para  val         :?��????						
*/
int8_t Lora_config(rt_device_t dev,LoraManager *lora_obj, uint8_t read_write,uint8_t reg_addr,uint8_t* val,uint8_t len)
{
	  int8_t res = -1;
	  uint8_t i = 0,recv_len=0;
	  //read_write ????????
	  //reg_addr   ???????????????
	  //0x01       ????????????????
		uint8_t cmd[32]={read_write,reg_addr,0x01};
		for(i=0;i<len;i++)
		{
			cmd[3+i] = val[i];
		}
    rt_kprintf("send lora cmd:");
		for(i=0;i<3+len;i++)
		{
				 rt_kprintf("%02x ",cmd[i]);
		}
		rt_kprintf("\n ");
		lora_obj->buffer_index = 0;
		/* flush stale data before sending command */
		{
			uint8_t _dummy[64];
			while (rt_device_read(dev, 0, _dummy, sizeof(_dummy)) > 0);
		}
		if(lora_obj->send_cmd(dev,(char*)cmd,3+len)<0)
		{
				rt_kprintf("lora send data failed \n");
			  return -1;
		}
    rt_kprintf("response:");
		
		recv_len = lora_obj->cmd_response(dev,lora_obj);
		rt_kprintf("...recv_len:%d\n",recv_len);
		if(recv_len>0)
		{
			 for(i=0;i<lora_obj->buffer_index;i++)
			 {
					 rt_kprintf("%02x ",lora_obj->data_buffer[i]);
			 }
			 rt_kprintf("\n "); 
			 res = 0;
			 lora_obj->buffer_index = 0;
		}
		else
		{
			 res = -1;
		}
		return res;
}

/*
???��?????
@para  baud_rate:  ??????     //LORA_BAUD_RATE_1200 ~ LORA_BAUD_RATE_115200
@note  ??????????? 19200bps  ?????????????????????
*/
void Config_Baud_Rate(rt_device_t dev, LoraManager *lora_obj,uint32_t baudrate)
{
		int8_t result;
	  uint32_t res =0;
		uint8_t buff[4];
	   
	  buff[0] = (baudrate >> 24) & 0xFF;
    buff[1] = (baudrate >> 16) & 0xFF;
    buff[2] = (baudrate >> 8)  & 0xFF;
    buff[3] =  baudrate        & 0xFF;
		result = Lora_config(dev,lora_obj,WRITE,REG_BAUD_RATE,buff,4);
	  
}

void Set_Mode(working_mode_t mode)
{
	 
		switch(mode)
		{
				case CONFIG_MODE:
												/* enter CONFIG_MODE (fixed 9600), then match host baud */
												MOD0(0);
												MOD1(0);
												is_lora_ready(200);
												reconfig_uart_baudrate(serial_ir,9600);
												break;
				case NORMAL_MODE:
												/* exit CONFIG_MODE, module uses configured baud, then match host */
												MOD0(1);
												MOD1(0);
												is_lora_ready(200);
												reconfig_uart_baudrate(serial_ir,115200);
												break;
				case LP_MODE:
					              MOD0(1);
												MOD1(1);
												break;
				default:break;							
		}
}


/*
????????????��???????
@para  ch:        ???       //CH0~CH31
@para  pwr:       ???��??   //PWR_11dBm ~ PWR_21dBm
@para  air_speed: ????       //AIR_SPEED_1_2K ~  AIR_SPEED_62_5K
*/
 
int8_t Config_Ch_Pwr_Airspeed(rt_device_t dev, LoraManager *lora_obj)
{
	  int8_t result;
	  uint32_t res =0;
		uint8_t buff[2];
	  res = ((lora_obj->lora_config.Channel<<5)|(lora_obj->lora_config.Transmitting_Power<<3)|lora_obj->lora_config.Air_Speed);
	  buff[0] =  (uint8_t)((res>>8)&0xff);
	  buff[1] =  (uint8_t)(res&0xff);
		result = Lora_config(dev,lora_obj,WRITE,REG_CH_PWR_AIR_SPEED,buff,2);
	  return result;
}


/*
??????????
@para mode : ??????  //PASS_THROUGH ~ IO_CONTROLLING
*/
int8_t Config_Working_Mode(rt_device_t dev, LoraManager *lora_obj)
{
	  int8_t res = -1;
	  uint8_t buff[2];
	  buff[0] = (uint8_t)((lora_obj->lora_config.working_mode>>8)&0xff);
	  buff[1] = (uint8_t)(lora_obj->lora_config.working_mode & 0xff);
		res = Lora_config(dev,lora_obj,WRITE,REG_WORKING_MODE,buff,2);
	  return res;
}


/*
??????????
@para  val   :?????????? //   ??��?????AUTO_ACK_ENABLE????AUTO_ACK_DISABLE | RETRANSMISSION(n)
*/
void Config_Auto_Ack(rt_device_t dev, LoraManager *lora_obj)
{
	  
}


/*
??????????
@para  local_group_num   :???????  HEX
*/
int8_t Config_Local_Group_num(rt_device_t dev, LoraManager *lora_obj)
{
	   int8_t res;
		 res = Lora_config(dev,lora_obj,WRITE,REG_LOCAL_GROUP_NUM,(uint8_t*)&lora_obj->lora_config.local_group_No,1); 
	   return res;
}


/*
?????????
@para  local_addr   :??????  HEX
*/
int8_t Config_Local_address(rt_device_t dev, LoraManager *lora_obj)
{
	   int8_t res;
		 res = Lora_config(dev,lora_obj,WRITE,REG_LOCAL_ADDR,(uint8_t*)&lora_obj->lora_config.local_addr,1); 
		 return res;
}


/*
??????????
@para  target_num   :??????  HEX
*/
int8_t Config_Target_Group_num(rt_device_t dev, LoraManager *lora_obj)
{
	   int8_t res;
		 res = Lora_config(dev,lora_obj,WRITE,REG_TARGET_GROUP_NUM,(uint8_t*)&lora_obj->lora_config.target_group_No,1); 
	   return res;
}


/*
?????????
@para  target_addr   :?????  HEX
*/
int8_t Config_Target_address(rt_device_t dev, LoraManager *lora_obj)
{
	   int8_t res;
		 res = Lora_config(dev,lora_obj,WRITE,REG_TARGET_ADDR,(uint8_t*)&lora_obj->lora_config.target_addr,1); 
	   return res;
}


/*
??�`��
*/
void Reset_Module(rt_device_t dev, LoraManager *lora_obj)
{
	    uint8_t val = 0x01;
		  Lora_config(dev,lora_obj,WRITE,REG_RESTART_MODULE,&val,1 ); 
}


/*
???RSSI
*/
void Read_RSSI(rt_device_t dev, LoraManager *lora_obj)
{
	   static uint8_t read_rssi[3] = {0x00, 0x01,0x01};
		 rt_device_write(dev,0,read_rssi,3);  
}


/*
?????????????????
*/
void Reset_Moudle_To_Default_Setting(rt_device_t dev, LoraManager *lora_obj)
{
		  uint8_t val = 0x01;
		  Lora_config(dev,lora_obj,WRITE,REG_RESET_FACTORY_SETTING,&val,1); 
}


/*
?????????????
@para  target_addr: 
*/
int8_t Config_Pakage_len(rt_device_t dev, LoraManager *lora_obj)
{
	   int8_t res = -1;
		 res = Lora_config(dev,lora_obj,WRITE,REG_DATA_LEN_AS_PACKET,(uint8_t*)&lora_obj->lora_config.Packet_length,1);
     return res;	
}


/*
??????????
???????????????????????????????????
*/
int8_t set_module_working_mode(rt_device_t dev, LoraManager *lora_obj)
{
	  //int8_t res = -1;
	  int8_t res_working_mode = -1;
	  int8_t res_package_len = -1;
	  int8_t res_local_group_num = -1;
	  int8_t res_local_address = -1;
	  int8_t res_target_group_num = -1;
	  int8_t res_target_address = -1;
	  int8_t res_channel_power = -1;
		switch(lora_obj->lora_config.working_mode)
		{
				//?????????
			  case PASS_THROUGH:
														//??????????
														rt_kprintf("Lora configure mode\n");
					                  /* 写寄存器必须进配置脚位，不信任 EEPROM 里的 mode */
					                  Set_Mode(CONFIG_MODE);
				                    rt_thread_mdelay(100);
				                    /*?????????????????9600???????????*/
														//???????????????
														lora_obj->buffer_index = 0;
														rt_kprintf("Set lora UART baud to 115200 for NORMAL_MODE");
														Config_Baud_Rate(dev,lora_obj,115200);
														rt_thread_mdelay(50);

				                    rt_kprintf("Set lora module to pass through mode\n");
				                    lora_obj->buffer_index = 0;
				                    res_working_mode = Config_Working_Mode(dev,lora_obj);           //??????lora?????"??????"????��??????????????
														/* wait AUX high to ensure module is ready before next command */
														if(!is_lora_ready(500))
														{
																				rt_kprintf("lora module not ready after working mode set!\n");
														}
				                    //?????????????
				                    rt_kprintf("Set data packet lenght to: %d(DEC)bytes\n",lora_obj->lora_config.Packet_length); 
				                    lora_obj->buffer_index = 0;
				                    res_package_len = Config_Pakage_len(dev,lora_obj);
				                    rt_thread_mdelay(50);
														//??????��?????
				                    rt_kprintf("Set lora local Group_num to: %d(DEC)\n",lora_obj->lora_config.local_group_No); 
				                    lora_obj->buffer_index = 0;
				                    res_local_group_num = Config_Local_Group_num(dev,lora_obj);     //??????lora?????"????????"????��?"??????"????��??????? 
														rt_thread_mdelay(50);
				                    //??????��????
				                    rt_kprintf("Set lora local address to:%d(DEC)\n",lora_obj->lora_config.local_addr);   
				                    lora_obj->buffer_index = 0;
														res_local_address = Config_Local_address(dev,lora_obj);           //??????lora?????"????????"????��?"?????"????��??????? 
				                    rt_thread_mdelay(50);
													  //?????????????
				                    rt_kprintf("Set lora target Group_num to: %d(DEC)\n",lora_obj->lora_config.target_group_No); 
				                    lora_obj->buffer_index = 0;
														res_target_group_num = Config_Target_Group_num(dev,lora_obj);     //??????lora?????"????????"????��?"???????"????��??????? 
														rt_thread_mdelay(50);
														//????????????
				                    rt_kprintf("Set lora target address to:%d(DEC)\n",lora_obj->lora_config.target_addr);   
				                    lora_obj->buffer_index = 0;
														res_target_address = Config_Target_address(dev,lora_obj);            //??????lora?????"????????"????��?"??????"????��??????? 
														rt_thread_mdelay(50);
														//?????????????????????
				                    rt_kprintf("set channel to :%d(DEC)\n",lora_obj->lora_config.Channel);
														switch(lora_obj->lora_config.Transmitting_Power)
														{
																case 0 : rt_kprintf("set transmitting power to:11dBm\n");break; 
																case 1 : rt_kprintf("set transmitting power to:14dBm\n");break; 
																case 2 : rt_kprintf("set transmitting power to:17dBm\n");break; 
																case 3 : rt_kprintf("set transmitting power to:21dBm\n");break; 
																default: break;
														}
														switch(lora_obj->lora_config.Air_Speed)
														{
																case 0 : rt_kprintf("set air speed to:1.2kbps\n");break;
																case 1 : rt_kprintf("set air speed to:2.4kbps\n");break;
																case 2 : rt_kprintf("set air speed to:4.8kbps\n");break;
																case 3 : rt_kprintf("set air speed to:9.6kbps\n");break;
																case 4 : rt_kprintf("set air speed to:19.2kbps\n");break;
																case 5 : rt_kprintf("set air speed to:38.4kbps\n");break;
																case 6 : rt_kprintf("set air speed to:50kbps\n");  break;
																case 7 : rt_kprintf("set air speed to:62.5kbps\n");break;			
																default: break;
														}
				                    /*??????
																	1.lora?????"????????"????"??????" ??????????????????10???????? 	
                                  2.?????????????????????��																	
														*/
														lora_obj->buffer_index = 0;
				                    res_channel_power =  Config_Ch_Pwr_Airspeed(dev,lora_obj);   
														rt_thread_mdelay(50);
														#if 0  //??????????????,???????????????????????
				                    //?????????????????5??
				                    rt_kprintf("?????????????????5??\n");
				                    Config_Auto_Ack(AUTO_ACK_DISABLE | RETRANSMISSION(5));
														#endif

														#if 0
				                    rt_kprintf("?????????????9600\n");
														Config_Baud_Rate(LORA_BAUD_RATE_9600);
														#endif 
														//??????????????????
				                    rt_kprintf("Exit lora configure mode\n");
														lora_obj->lora_config.mode = NORMAL_MODE;
				                    Set_Mode(NORMAL_MODE);
														break;
				//????????? 
				case P2P:            
														break;
				//??????????
        case MASTER_SLAVE:
                            break;
				//?????��???
				case REPEATER:
													  break;
				//?????????
				case POLLING:
														break;
				//???????????
				//case SCHEDULED_REPORTING:
														//break;
				//????????
				//case HANDOFF:
													  //break;
				//????IO??????
				//case IO_CONTROLLING:
														//break;
				default:break;
		}
		rt_kprintf("\n");
    rt_kprintf("res_working_mode:%d\n",res_working_mode);
		rt_kprintf("res_package_len:%d\n",res_package_len);
		rt_kprintf("res_local_group_num:%d\n",res_local_group_num);
		rt_kprintf("res_local_address:%d\n",res_local_address);
		rt_kprintf("res_target_group_num:%d\n",res_target_group_num);
	  rt_kprintf("res_target_address:%d\n",res_target_address);
		rt_kprintf("res_channel_power:%d\n",res_channel_power);
    return (res_working_mode==0 && res_package_len==0 && res_local_group_num==0 && res_local_address==0 && res_target_group_num ==0 &&res_target_address==0 &&res_channel_power ==0);
}	



/*?????LORA???*/
void Lora_init(void)
{
	  rt_pin_mode(MOD0_PIN , PIN_MODE_OUTPUT);
	  rt_pin_mode(MOD1_PIN , PIN_MODE_OUTPUT);
	  rt_pin_mode(AUX_PIN , PIN_MODE_INPUT);
    MOD0(0);
	  MOD1(0);
	  rt_thread_mdelay(50);
		//????????
	  uart6_init();
	  is_lora_ready(1000)?(rt_kprintf("lora is ready!\n")):(rt_kprintf("lora is not ready or lora is not available!\n"));
}

