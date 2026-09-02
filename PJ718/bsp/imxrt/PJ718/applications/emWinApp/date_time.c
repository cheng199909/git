#include "string.h"
#include "stdlib.h"
#include <stdbool.h>
#include <stdlib.h>

#include "date_time.h"



 
bool isLeap(struct date val)  
{
	bool leap = false;

	if ((val.year % 4 == 0 && val.year % 100 != 0) || val.year % 400 == 0)
		leap = true;

	return leap;
}

int numberOfDays(struct date val)   
{
	int days;

	const int daysPerMonth[12] = { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };

	if (val.month == 2 && isLeap(val))
		days = 29;
	else
		days = daysPerMonth[val.month - 1];

	return days;
}
