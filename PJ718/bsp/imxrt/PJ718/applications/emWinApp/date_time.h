#ifndef _DATE_TIME_H
#define _DATE_TIME_H
#include <stdbool.h>

struct date
{
	int month;
	int year;
};

bool isLeap(struct date val);
int numberOfDays(struct date val);


#endif
