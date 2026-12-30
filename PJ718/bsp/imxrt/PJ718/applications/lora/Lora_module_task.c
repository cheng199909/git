/*
* Copyright (c) 2006-2021, RAYGE Development Team
*
*
*
* Change Logs:
* Date           Author       Notes
* 2021-12-10      Neo      first version
*/
#include "A39-T433A21S1a.h"
#include <rtthread.h>
#include <rtdevice.h>
#include "public.h"
#include "LRC.h"
#include "IR-SF6.h"
#include "i2c_devices.h"
#include <stdlib.h>
#include <stdio.h>
#include <string.h>
#include <stddef.h>
#include "eeprom.h"
#include "parameter.h"
#include "ui.h"
#include "ui_helpers.h"
#include "ff.h"
#include "lora_host_link.h"

/*****************************�̶߳�ջ�����ȼ���ʱ��Ƭ�궨��***************/
#define THREAD_STACK_SIZE 512
#define THREAD_PRIORITY   2
#define THREAD_TIMESLICE  500
extern lv_obj_t * lv_msgbox(const char* msg);
extern char* get_peak_reading(void);
extern rt_mutex_t mutex_sync; 
extern rt_bool_t get_measuring_sta(void);
extern char printf_file_path[32];
rt_sem_t rssi_read_sem = RT_NULL;
uint16_t calculate_checksum(const uint8_t *data, int length);
/*
+------------+----------------------+--------------------+------------+------------+------------+------------+-----------+-----------+
| ֡ͷ (1B)| ���ļ���С (3B)| �ܰ��� (2B)| �������� (1B) | ����� (2B) | ���ݳ��� (1B) | ���� (N �ֽ�) | У�� (1B)  | ֡β (1B) |
+------------+----------------------+--------------------+------------+------------+------------+------------+-----------+-----------+
*/

typedef enum
{
    LORA_DATA_TYPE_MEASUREMENT = 0,
    LORA_DATA_TYPE_FILE = 1
} lora_data_type_t;

 

#define MAX_RETRIES 5
#define TIMEOUT 200



// ����һ�����������ڻ�ȡָ���ļ��Ĵ�С
long get_file_size(const char *file_path) 
{
    FIL file;  // ����һ�� FatFS �ļ�����
    FRESULT res;  // ����һ�� FatFS �����������
	  rt_kprintf("tring to open:%s\n",file_path);
    // ������ֻ��������ģʽ���ļ�
    res = f_open(&file, file_path, FA_READ | FA_OPEN_EXISTING);
    if (res != FR_OK) 
		{
        // ������ļ�ʧ�ܣ���ӡ������Ϣ
        rt_kprintf("Error: Unable to open file %s\n", file_path);
        return -1;
    }

    // ��ȡ�ļ���С
    long size = f_size(&file);

    // �ر��ļ�
    f_close(&file);

    return size;
}


bool wait_for_ack(rt_device_t dev, struct _loramanager *lora_obj, uint8_t expected_packet_no)
{
      uint8_t ack[4];
      int bytes_read = 0;
      uint8_t retry_count = 0;

      //rt_kprintf("\nWaiting for ACK for packet %d...\n", expected_packet_no);

      bytes_read = lora_obj->cmd_response(dev, lora_obj);
			rt_kprintf("Bytes read: %d\nACK content: ", bytes_read);

			for (int i =16; i < bytes_read; i++)
			{
					rt_kprintf("%x ", lora_obj->data_buffer[i]);
			}
			rt_kprintf("\n");

			// ��� ACK ��Ϣ�Ƿ�����
			if (bytes_read == 20 && lora_obj->data_buffer[16] == 0xEE && lora_obj->data_buffer[17] == 0xFF)
			{
					uint8_t ack_packet_no = lora_obj->data_buffer[18];
					uint8_t checksum = lora_obj->data_buffer[19];

					// ��֤У���������
					if (checksum == calculate_checksum(lora_obj->data_buffer+16, 3) && ack_packet_no == expected_packet_no)
					{
							rt_kprintf("Received valid ACK for packet %d.\n", expected_packet_no);
							return true;
					}
					else
					{
							rt_kprintf("Invalid ACK: checksum or packet number mismatch!\n");
					}
			}

      // ��ʱ����
      rt_kprintf("Timeout waiting for ACK for packet %d.\n", expected_packet_no);
      return false;
}




uint16_t calculate_checksum(const uint8_t *data, int length) {
    uint16_t checksum = 0;
    for (int i = 0; i < length; i++) {
        checksum += data[i];  // ���ֽ��ۼ�
    }
    return checksum & 0xFFFF;  // ���� 16 λ
}

void send_lora_data_with_type(rt_device_t dev, struct _loramanager* lora_obj, uint8_t data_type)
{
    char lora_data[1024];  // �������ݻ������㹻��
    char packet[230];      // �������ݰ�������������Ϊ 230 �ֽ�
    int payload_size;
    memset(packet,0,230);
    // ��������͵���������
    payload_size = snprintf(lora_data, sizeof(lora_data),
                            "%d,%d,%d,%s,%s,%s,%s,%s,%s,%s,%d,%d,%d",
                            get_write_sta(),
                            get_measuring_sta(),
		                        get_peak_sta(),
		                        get_project_no(),
		                        get_device_id(),
                            get_location(),
                            get_inpector(),
                            get_cur_mval_share(),
                            get_peak_reading(),
                            get_auto_gas_reading(0, get_unit())->Unit,
		                        get_measuring_mode(),
							              get_selected_ppm(),
							              get_selected_ppm_percentage_reading()
		);
    //rt_kprintf("[DEBUG] payload_size=%d, lora_data=[%s]\n", payload_size, lora_data);
    //rt_kprintf("[DEBUG] hex: ");
    //for (int i = 0; i < payload_size; i++) 
		//{
			//rt_kprintf("%02X ", (unsigned char)lora_data[i]);
		//}
    //rt_kprintf("\n");
    if(payload_size <= 0 || payload_size >= sizeof(lora_data))
		{
        rt_kprintf("Failed to format LoRa data or data too large.\n");
        return;
    }

    const int max_payload_per_packet = 208;  
    int total_packets = (payload_size + max_payload_per_packet - 1) / max_payload_per_packet;

    for (int packet_no = 1; packet_no <= total_packets; packet_no++) 
	  {
        int offset = (packet_no - 1) * max_payload_per_packet;
        int current_payload_length = (payload_size - offset > max_payload_per_packet) ? max_payload_per_packet : (payload_size - offset);
        int index = 0;
        // �������ݰ�֡ͷ
        snprintf(&packet[index], sizeof(packet) - index, "STX");
        index += 3;
        // ���Ӹ��ش�С���ܰ�������ǰ����š��������͡���ǰ���س���
        index += snprintf(&packet[index], sizeof(packet) - index, "|%04d|%02d|%02d|%c|%03d|",payload_size, total_packets, packet_no, data_type + '0', current_payload_length);
        
			  // �������ݸ���
        if (index + current_payload_length >= sizeof(packet)) 
				{
            rt_kprintf("Packet size exceeds buffer limit.\n");
            return;
        }
        memcpy(&packet[index], &lora_data[offset], current_payload_length);

        index += current_payload_length;
				//rt_kprintf("Checksum calculation range: %.*s\n", index, packet);

         uint16_t checksum = calculate_checksum((uint8_t*)packet, index);
        index += snprintf(&packet[index], sizeof(packet) - index, "|%04X|ETX", checksum);
				//rt_kprintf("Calculated checksum: %04X\n", checksum);


        int ret = lora_obj->send_cmd(dev, (uint8_t*)packet, index);
        if (ret < 0) 
				{
            rt_kprintf("Failed to send packet %d.\n", packet_no);
            return;
        }
				//rt_kprintf("packet:%s\n",packet);
        //rt_kprintf("Sent packet %d/%d, data length: %d\n", packet_no, total_packets, current_payload_length);
    }
}

void send_file_with_optimized_protocol(rt_device_t dev, struct _loramanager* lora_obj, const char* file_path, uint8_t data_type) 
{
    char packet[230];          
    char read_buffer[40];    
    const int max_payload_per_packet = 40;  
    FIL file;                 
    FRESULT res;
    UINT bytes_read;
    UINT file_size = 0;
    UINT total_packets = 0;
    UINT packet_no = 0;
 
    res = f_open(&file, file_path, FA_READ);
    if (res != FR_OK) {
        rt_kprintf("Failed to open file: %s (Error Code: %d)\n", file_path, res);
        return;
    }
		memset(packet,0,230);
 
    file_size = f_size(&file);
    total_packets = (file_size + max_payload_per_packet - 1) / max_payload_per_packet;
    //rt_kprintf("File: %s, Size: %d bytes, Total Packets: %d\n", file_path, file_size, total_packets);
    while (packet_no < total_packets) 
		{
 
        res = f_read(&file, read_buffer, sizeof(read_buffer), &bytes_read);
        if (res != FR_OK || bytes_read == 0) 
				{
            rt_kprintf("Failed to read file: %s (Error Code: %d)\n", file_path, res);
            break;
        }
        int offset = 0;
       
        while (offset < bytes_read && packet_no < total_packets) 
				{
            int current_payload_length = (file_size - packet_no * max_payload_per_packet > max_payload_per_packet)
                                            ? max_payload_per_packet
                                            : (file_size - packet_no * max_payload_per_packet);
            int index = 0;
          
            snprintf(&packet[index], sizeof(packet) - index,"STX");
            index += 3;
            index += snprintf(&packet[index], sizeof(packet) - index, "|%04d|%02d|%02d|%c|%03d|",file_size, total_packets, packet_no + 1, data_type + '0', current_payload_length);
            if (index + current_payload_length >= sizeof(packet)) 
						{
                rt_kprintf("Packet size exceeds buffer limit.\n");
                f_close(&file);
                return;
            }
         
            memcpy(&packet[index], &read_buffer[offset], current_payload_length);
            index += current_payload_length;
            offset += current_payload_length;
             uint16_t checksum = calculate_checksum((uint8_t*)packet, index);
            index += snprintf(&packet[index], sizeof(packet) - index, "|%04X|ETX", checksum);
           
						//rt_kprintf("send data:%s\n",packet);
            int ret = lora_obj->send_cmd(dev, (uint8_t*)packet, index);
            if (ret < 0) 
						{
                rt_kprintf("Failed to send packet %d.\n", packet_no + 1);
                f_close(&file);
                return;
            }
						rt_thread_mdelay(15);
           
            //rt_kprintf("Sent packet %d/%d, data length: %d\n", packet_no + 1, total_packets, current_payload_length);
            packet_no++;
        }
    }
		//rt_kprintf("send file done!\n");
    // �ر��ļ�
    f_close(&file);
}



void send_data(rt_device_t dev,struct _loramanager* lora_obj)
{
	  switch((int)lora_obj->lora_config.mode)
		{
				case NORMAL_MODE:
		                    send_lora_data_with_type(dev,lora_obj,LORA_DATA_TYPE_MEASUREMENT);
												break;
 
				default:break;
		}
}

/*
 * Host 回包：与 CIEP 完全相同的 STX|...|ETX 封装（已验证可被 PC 收到）
 * data_type 使用 2，载荷为 H1 文本
 */
void send_host_payload(rt_device_t dev, struct _loramanager* lora_obj, const char* payload, int payload_size)
{
    char packet[230];
    int index;
    int chunk;
    int maxc;
    int sent;
    int npkt;
    int pkt;
    int ok;
    uint16_t checksum;
    int ret;
    uint8_t t;
    uint8_t rdy;

    ok = 1;
    maxc = 180;
    sent = 0;
    pkt = 1;
    npkt = 1;
    t = 0U;
    rdy = 0U;
    switch (((payload == RT_NULL) || (payload_size <= 0) || (payload_size > 640)) ? 1 : 0)
    {
        case 1:
            rt_kprintf("[LoraHost] send_host_payload bad len=%d\n", payload_size);
            ok = 0;
            break;
        default:
            npkt = (payload_size + maxc - 1) / maxc;
            break;
    }
    while ((ok != 0) && (sent < payload_size))
    {
        chunk = payload_size - sent;
        switch (chunk > maxc ? 1 : 0)
        {
            case 1:
                chunk = maxc;
                break;
            default:
                break;
        }
        t = 0U;
        rdy = 0U;
        while (t < 3U)
        {
            switch (is_lora_ready(400) ? 1U : 0U)
            {
                case 1U:
                    rdy = 1U;
                    t = 3U;
                    break;
                default:
                    rt_thread_mdelay(80);
                    t++;
                    break;
            }
        }
        switch (rdy)
        {
            case 0U:
                rt_kprintf("[LoraHost] AUX not ready, skip STX ack\n");
                ok = 0;
                break;
            default:
                rt_thread_mdelay(40);
                (void)memset(packet, 0, sizeof(packet));
                index = 0;
                index += snprintf(&packet[index], sizeof(packet) - (size_t)index, "STX");
                index += snprintf(&packet[index], sizeof(packet) - (size_t)index,
                                  "|%04d|%02d|%02d|2|%03d|",
                                  payload_size, npkt, pkt, chunk);
                switch ((index + chunk) >= (int)sizeof(packet) ? 1 : 0)
                {
                    case 1:
                        rt_kprintf("[LoraHost] STX packet overflow\n");
                        ok = 0;
                        break;
                    default:
                        (void)memcpy(&packet[index], &payload[sent], (size_t)chunk);
                        index += chunk;
                        checksum = calculate_checksum((uint8_t *)packet, index);
                        index += snprintf(&packet[index], sizeof(packet) - (size_t)index,
                                          "|%04X|ETX", (unsigned int)checksum);
                        ret = lora_obj->send_cmd(dev, (uint8_t *)packet, index);
                        rt_kprintf("[LoraHost] STX tx pkt=%d/%d len=%d write=%d\n",
                                   pkt, npkt, index, ret);
                        sent += chunk;
                        pkt++;
                        break;
                }
                break;
        }
    }
}



int8_t Lora_data_process(rt_device_t dev,struct _loramanager* lora_obj)
{
	  static uint8_t module_exist_sta = 0,module_contact_sta =0;
	  int8_t res = -1;
	   
  
    if((lora_obj->data_buffer[0] == 0x00) && (lora_obj->data_buffer[1] == 0x01) && (lora_obj->data_buffer[2] == 0x01))  
    {
        
        lora_obj->env_rssi  = ((lora_obj->data_buffer[3] << 8) | lora_obj->data_buffer[4]) - 65536;
			  lora_obj->data_rssi = ((lora_obj->data_buffer[5] << 8) | lora_obj->data_buffer[6]) - 65536;
			  //rt_kprintf("rssi_env:%d\n" ,lora_obj->env_rssi);
        //rt_kprintf("rssi_data:%d\n",lora_obj->data_rssi);
			  module_exist_sta = 0;
			  module_contact_sta++;                                                   
			  if(module_contact_sta>20)
				{
					 module_contact_sta = 0;
					 lora_obj->lora_config.connect_sta = LORA_LOST_CONTACT;
				}
				res = 1;
    }
		else if(strncmp((char*)lora_obj->data_buffer,":CIEP",5)==0)
		{
		    //rt_kprintf("lora:%s\n",lora_obj->data_buffer);
			  send_data(dev,lora_obj);
			  lora_obj->lora_config.connect_sta =  LORA_CONNECTTED;
			  module_contact_sta = 0;
		}
		else                                                        								 
		{
			  module_exist_sta++;  
			  module_contact_sta++;
			  if(module_exist_sta>50 && module_contact_sta > 50)
				{
					module_exist_sta = 0;
					module_contact_sta = 0;
				//	lora_obj->lora_config.connect_sta = LORA_NOT_EXIST;
					lora_obj->lora_config.connect_sta = LORA_LOST_CONTACT; 
				}
				res = 4;
		}
		return res;
}


/*
* @description     
* @param obj       
* @return		      
*/
ALIGN(RT_ALIGN_SIZE)
static char thread_lora_get_data_stack[4096];
static struct rt_thread thread_lora_get_data;

/* 无线页 OK 弹窗；开机/Host 恢复走静默，避免再点一次 OK */
static void CfgShowBox(uint8_t Silent, uint8_t Ok)
{
    const char *Msg;

    Msg = RT_NULL;
    switch (Silent)
    {
        case 0U:
            Msg = (Ok != 0U) ? _("set_success") : _("set_failed");
            break;
        default:
            break;
    }
    switch ((Msg != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            lv_msgbox(Msg);
            break;
        default:
            break;
    }
}

static void CfgSilentFail(void)
{
    LoraMonitor.CfgRetry++;
    switch ((LoraMonitor.CfgRetry < 3U) ? 1U : 0U)
    {
        case 1U:
            LoraMonitor.CfgSilent = 1U;
            LoraMonitor.lora_config.mode = CONFIG_MODE;
            rt_thread_mdelay(200);
            break;
        default:
            LoraMonitor.lora_config.connect_sta = -1;
            LoraMonitor.lora_config.mode = NORMAL_MODE;
            break;
    }
}

/* 等同无线页 OK：Silent=1 不弹窗 */
void LoraCfg_ClickOk(uint8_t Silent)
{
    switch (LoraHost_GetMode())
    {
        case LORA_LINK_HOST:
            break;
        default:
            LoraMonitor.lora_config.working_mode = PASS_THROUGH;
            LoraMonitor.CfgSilent = Silent;
            LoraMonitor.CfgRetry = 0U;
            LoraMonitor.lora_config.mode = CONFIG_MODE;
            rt_kprintf("lora click OK silent=%u\n", (unsigned int)Silent);
            break;
    }
}

static void ApplyCfgFromTask(void)
{
    uint8_t Ok;
    uint8_t Silent;
    rt_device_t Dev;

    Dev = get_lora_fd();
    Silent = LoraMonitor.CfgSilent;
    LoraMonitor.CfgSilent = 0U;
    Ok = 0U;
    switch ((Dev == RT_NULL) ? 1U : 0U)
    {
        case 1U:
            break;
        default:
            Ok = (set_module_working_mode(Dev, &LoraMonitor) != 0) ? 1U : 0U;
            break;
    }
    switch (Ok)
    {
        case 1U:
            LoraMonitor.lora_config.connect_sta = 0;
            LoraMonitor.lora_config.mode = NORMAL_MODE;
            LoraMonitor.CfgRetry = 0U;
            rt_kprintf("lora config ok\n");
            CfgShowBox(Silent, 1U);
            break;
        default:
            rt_kprintf("lora config failed*********\n");
            CfgShowBox(Silent, 0U);
            switch (Silent)
            {
                case 1U:
                    CfgSilentFail();
                    break;
                default:
                    break;
            }
            break;
    }
}

void lora_get_data_entry(void *parameter)
{
	  uint8_t read_rssi[3] = {0x00, 0x01, 0x01};
	  static uint16_t timeout = 0;
		static uint8_t read_rssi_cnt = 0;
    while(1)
    {
			      //rt_kprintf("Loramonitor.lora_config.mode:%d\n",LoraMonitor.lora_config.mode);
				    switch(LoraMonitor.lora_config.mode)
						{
										case NORMAL_MODE:
											              if (LoraHost_CfgBusy() != 0U)
											              {
											                  rt_thread_mdelay(20);
											                  break;
											              }
											              if (LoraHost_GetMode() == LORA_LINK_HOST)
											              {
											                  LoraHost_Poll();
											                  break;
											              }
											              //rt_kprintf("normal mode..\n");
											              if(LoraMonitor.cmd_response(get_lora_fd(),&LoraMonitor)>0)
																		{
																		    Lora_data_process(get_lora_fd(),&LoraMonitor);
																		}
																		read_rssi_cnt++;
																		if(read_rssi_cnt>20)
																		{
																				read_rssi_cnt = 0;
																				//��ȡRSSI
																				LoraMonitor.send_cmd(get_lora_fd(),read_rssi,sizeof(read_rssi));
																				if(LoraMonitor.cmd_response(get_lora_fd(),&LoraMonitor)>0)
																				{
																							Lora_data_process(get_lora_fd(),&LoraMonitor);
																				}
																				LoraMonitor.buffer_index = 0;
																				rt_memset(LoraMonitor.data_buffer,0,sizeof(LoraMonitor.data_buffer));
																		}
																		break;
										case CONFIG_MODE:
																		ApplyCfgFromTask();
																		break;
										case PRINT_MODE:
																		if(LoraMonitor.cmd_response(get_lora_fd(),&LoraMonitor)>0)
																		{
																		    Lora_data_process(get_lora_fd(),&LoraMonitor);
																		}
																		break;
										default:break; 
						}
    }
}



 
/******************** 空速合法化(无线页仅5/6/7，旧EEPROM常为1=2.4k) ********************/
static void LoraFixAir(void)
{
    uint8_t air;
    uint8_t need;

    air = LoraMonitor.lora_config.Air_Speed;
    need = 0U;
    switch (air)
    {
        case AIR_SPEED_38_4K:
        case AIR_SPEED_50K:
        case AIR_SPEED_62_5K:
            break;
        default:
            need = 1U;
            break;
    }
    switch (need)
    {
        case 1U:
            LoraMonitor.lora_config.Air_Speed = AIR_SPEED_62_5K;
            eeprom_i2c_write(LORA_CONFIG_ADDR,
                             (uint8_t *)&LoraMonitor.lora_config,
                             sizeof(LoraMonitor.lora_config));
            rt_kprintf("lora Air_Speed %u -> 7 (62.5k)\r\n", (unsigned)air);
            break;
        default:
            break;
    }
}

static void BootCfgRetry(void)
{
    uint8_t Try;
    uint8_t Ok;

    Try = 0U;
    Ok = 0U;
    while (Try < 3U)
    {
        switch ((set_module_working_mode(get_lora_fd(), &LoraMonitor) != 0) ? 1U : 0U)
        {
            case 1U:
                Ok = 1U;
                Try = 3U;
                break;
            default:
                Try++;
                rt_thread_mdelay(200);
                break;
        }
    }
    switch (Ok)
    {
        case 1U:
            rt_kprintf("lora config ok\n");
            LoraMonitor.lora_config.connect_sta = 0;
            break;
        default:
            rt_kprintf("lora config failed\n");
            LoraMonitor.lora_config.connect_sta = -1;
            break;
    }
}

void lora_module_task(void)
{
	      rt_kprintf("lora_module_task init...\n");
	      uint8_t cnt = 0;
	      rt_err_t err;
	      extern Lora_Config_t Lora_default_config;
	      uint8_t flag = 0;
				rssi_read_sem = rt_sem_create("rssi_read_sem",0,RT_IPC_FLAG_FIFO);
	      if(rssi_read_sem)
	      {
						rt_kprintf("rssi_read_sem created!\n");
				}

        Lora_init();

	      eeprom_i2c_read(LORA_WRITE_FLAG,1,(uint8_t*)&flag); 
				if(flag!=0x5A)
				{
					   rt_kprintf("lora set default setting\n");
						 eeprom_i2c_write(LORA_CONFIG_ADDR,(uint8_t*)&LoraMonitor.lora_default_config,sizeof(LoraMonitor.lora_default_config)); 
					   flag =0x5A;
					   eeprom_i2c_write(LORA_WRITE_FLAG, &flag,1);
				}
				eeprom_i2c_read(LORA_CONFIG_ADDR,sizeof(LoraMonitor.lora_config),(uint8_t*)&LoraMonitor.lora_config);
				LoraAir_LoadRam();
				LoraFixAir();
        rt_kprintf("\nPacket_length  : %d(DEC)bytes\n", LoraMonitor.lora_config.Packet_length);
				rt_kprintf("Air_Speed : %d(DEC) \n", LoraMonitor.lora_config.Air_Speed);
				rt_kprintf("Channel   : %d(DEC) \n", LoraMonitor.lora_config.Channel);
				rt_kprintf("local_addr   : %d(DEC) \n", LoraMonitor.lora_config.local_addr);
				rt_kprintf("local_group_No   : %d(DEC) \n", LoraMonitor.lora_config.local_group_No);
				rt_kprintf("mode   : %d(DEC) \n", LoraMonitor.lora_config.mode);
				rt_kprintf("working_mode   : %d(DEC) \n", LoraMonitor.lora_config.working_mode);
				rt_kprintf("Transmitting_Power   : %d(DEC) \n", LoraMonitor.lora_config.Transmitting_Power);
				rt_kprintf("target_group_No   : %d(DEC) \n", LoraMonitor.lora_config.target_group_No);
				rt_kprintf("target_addr   : %d(DEC) \n", LoraMonitor.lora_config.target_addr);

        BootCfgRetry();
        LoraMonitor.CfgSilent = 0U;
        LoraMonitor.CfgRetry = 0U;
        LoraMonitor.lora_config.mode = NORMAL_MODE;
        LoraHost_Restore();

				rt_thread_init(&thread_lora_get_data,
									 "lora_get_data_entry",
									 lora_get_data_entry,
									 RT_NULL,
									 &thread_lora_get_data_stack[0],
									 sizeof(thread_lora_get_data_stack),8,50);
				err = rt_thread_startup(&thread_lora_get_data);

				if (err == RT_EOK)
				{
						rt_kprintf("lora_get_data_entry created!\n");
				}
				else
				{
						rt_kprintf("creating lora_get_data_entry failed!\n");
				}
}
