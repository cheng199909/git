#ifndef _MAINTASK_H
#define _MAINTASK_H
#include <rtthread.h>
#include <rtdevice.h>

void MainTask(void);
 
rt_sem_t get_write_file_msg_sem(void);
#endif

