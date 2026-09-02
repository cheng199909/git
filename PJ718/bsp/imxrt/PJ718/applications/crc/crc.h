#ifndef _CRC_H_
#define _CRC_H_

 

#include "stdint.h"

typedef struct{
  uint8_t High;
  uint8_t Low;
}crc_t;

crc_t GetCrc(uint8_t *Array,uint16_t Len);
uint8_t CheckCrc(uint8_t *pushMsg,uint8_t usDataLen);
#endif
