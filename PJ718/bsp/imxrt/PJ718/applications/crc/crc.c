#define _CRC_C_

#include "crc.h"

crc_t GetCrc(uint8_t *Array,uint16_t Len)
{
    uint16_t  IX,IY,CRC;
		crc_t crc_res;
		uint8_t Rcvbuf[2];
    CRC=0xFFFF;//set all 1
    if (Len<=0)
		{
        CRC = 0;
		}
		else
		{
				Len--;
				for (IX=0;IX<=Len;IX++)
				{
						CRC=CRC^(unsigned int)(Array[IX]);
						for(IY=0;IY<=7;IY++)
						{
										if ((CRC&1)!=0 )
										  CRC=(CRC>>1)^0xA001;
										else
										  CRC=CRC>>1;    
						}
				}

		}
		Rcvbuf[0] = (CRC & 0xff00)>>8; //高位置
		Rcvbuf[1] = (CRC & 0x00ff);    //低位置
		crc_res.High = Rcvbuf[0];
		crc_res.Low = Rcvbuf[1];
    return crc_res;
}


uint8_t CheckCrc(unsigned char *pushMsg,unsigned char usDataLen)
{
		static crc_t crc; 
		crc = GetCrc(pushMsg,usDataLen);
		if(0 == (crc.Low | crc.High))
		{
			return 1;
		}
		else
		{
			return 0;
		}
}


