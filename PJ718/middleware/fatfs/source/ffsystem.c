/*------------------------------------------------------------------------*/
/* OS Dependent Functions for FatFs — RT-Thread                            */
/* (C)ChaN, 2017                                                          */
/*------------------------------------------------------------------------*/

#include "ff.h"
#include <rtthread.h>

#if FF_USE_LFN == 3    /* Dynamic memory allocation */

void* ff_memalloc(UINT msize)
{
    return rt_malloc(msize);
}

void ff_memfree(void* mblock)
{
    rt_free(mblock);
}

#endif

#if FF_FS_REENTRANT    /* Mutual exclusion */

int ff_cre_syncobj(BYTE vol, FF_SYNC_t* sobj)
{
    char name[16];
    rt_snprintf(name, sizeof(name), "fatfs%u", vol);
    *sobj = rt_mutex_create(name, RT_IPC_FLAG_FIFO);
    return (int)(*sobj != RT_NULL);
}

int ff_del_syncobj(FF_SYNC_t sobj)
{
    rt_mutex_delete(sobj);
    return 1;
}

int ff_req_grant(FF_SYNC_t sobj)
{
    /* FF_FS_TIMEOUT is in ms; convert to RT-Thread ticks */
    rt_err_t err = rt_mutex_take(sobj, rt_tick_from_millisecond(FF_FS_TIMEOUT));
    return (int)(err == RT_EOK);
}

void ff_rel_grant(FF_SYNC_t sobj)
{
    rt_mutex_release(sobj);
}

#endif
