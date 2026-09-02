#include "fsl_ocotp.h"
#include <stdint.h>
#include <rthw.h>
#include <rtthread.h>

#define EXAMPLE_OCOTP_FUSE_MAP_ADDRESS 0x22
#define EXAMPLE_OCOTP_FUSE_WRITE_VALUE 0x17345578


rt_bool_t get_ocotp_val(void)
{
			uint32_t  id0;
	    rt_bool_t res = RT_FALSE;
	    OCOTP_Init(OCOTP,CLOCK_GetFreq(kCLOCK_IpgClk));
	    if (0x00U == (OCOTP_LOCK_MAC_ADDR_MASK & OCOTP_ReadFuseShadowRegister(OCOTP, 0x00)))
			{
					id0 = OCOTP_ReadFuseShadowRegister(OCOTP, EXAMPLE_OCOTP_FUSE_MAP_ADDRESS);
					if(id0 == EXAMPLE_OCOTP_FUSE_WRITE_VALUE)
					{
							//rt_kprintf("The new value is 0x%08X\r\n",id0);
						  res = RT_TRUE;
					}
					else
					{
							//rt_kprintf("BOCOTP value error!0x%08X\r\n\n",id0);
						  res = RT_FALSE;
					}
			}
			else
			{
					//rt_kprintf("OCOTP_ReadFuseShadowRegister error!\n");
				  res = RT_FALSE;
			}
			return res;
}
