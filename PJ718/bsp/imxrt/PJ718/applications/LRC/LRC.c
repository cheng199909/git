#include "LRC.h"


/*表结构体*/
typedef struct table_t
{
    unsigned char ch;
    int val;
} str_to_dec_t;


/*字符与十进制关系表--用于LRC查表校验*/
str_to_dec_t table_of_value[] =
{
    {'0', 48}, {'1', 49}, {'2', 50}, {'3', 51},
    {'4', 52}, {'5', 53}, {'6', 54}, {'7', 55},
    {'8', 56}, {'9', 57}, {'A', 65}, {'B', 66},
    {'C', 67}, {'D', 68}, {'E', 69}, {'F', 70},
    {'.', 46}, {'/', 47}, {'P', 80}, {'M', 77},
    {'V', 86}, {'O', 79}, {'L', 76}, {'U', 85},
    {'E', 69}, {'G', 71},
};


char hex[] = {'0', '1', '2', '3', '4', '5', '6', '7', '8', '9', 'A', 'B', 'C', 'D', 'E', 'F'};


/*计算LRC校验和 --最终以十六进制字符串形式返回*/
void Cal_LRC( char *s, uint8_t len, char *lrc_hex)
{
    uint8_t i = 0;
    uint16_t lrc = 0;
    uint8_t hex_arr[2] = {0};

    /*累加求和*/
    for(i = 0; i < len; i++)
    {
        lrc += s[i];
    }

    /*计算最终的LRC十进制校验值*/
    lrc = 255 - lrc % 256 + 1;
    //rt_kprintf("lrc:%d\n",lrc);
    /*将十进制校验和转换为十六进制并转换成字符返回*/
    i = 0;

    while(lrc)
    {
        hex_arr[i++] =	lrc % 16;
        lrc = lrc / 16;
    }

    lrc_hex[0] = hex[hex_arr[1]];    //最后计算结果低位放在hex_arr[1]中，赋值的时候要注意不能搞反，最终结果的低位放在lrc_hex[0]中返回
    lrc_hex[1] = hex[hex_arr[0]];    //最后计算结果高位放在hex_arr[0]中，最终结果的高位放到lrc_hex[1]中返回
    //rt_kprintf("lrc_cal::%c%c\n",lrc_hex[0],lrc_hex[1]);
}



/*LRC比较--接收到的LRC值与计算得到的LRC值做比较*/
rt_bool_t Is_LRC_Correct(const char *recv_lrc, const char *cal_lrc)
{
    return (( recv_lrc[0] == cal_lrc[0] ) && ( recv_lrc[1] == cal_lrc[1]) );
}


/*比较地址*/
rt_bool_t Is_ADD_Correct(const char *res_add, const char *exp_add)
{
    return ( (res_add[0] == exp_add[0]) && (res_add[1] == exp_add[1]) );
}
