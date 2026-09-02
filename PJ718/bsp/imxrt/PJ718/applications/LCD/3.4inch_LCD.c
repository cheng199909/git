#include <rthw.h>
#include <rtdevice.h>
#include <rtthread.h>
#include "drv_spi_bus.h"
#include "./delay/core_delay.h"  
#include "spi-lcd.h"
/*
NOTE:VCC=2.8-3.3V,IOVCC=1.8-3.3V
Display resolution:480*480
params->dsi.vertical_sync_active=10
params->dsi.vertical_backporch=60
params->dsi.vertical_frontporch=40
params->dsi.horizontal_sync_active=8
params->dsi.horizontal_backporch=56
params->dsi.horizontal_frontporch=20
params->RGB_CLOCK=(20)Mhz
Frame Rate=60HZ
*/
 

//****************************************************************
void write_command (unsigned char y) // (uchar y,uchar x)
{
		unsigned char i;
	   
	  csb(0);            //a falling from CS pin enables the spi interface
		sclb(0);           
	  sdi(0);  	         //for 3 lines spi ,the data format is : D/CX D8.....D0  --- D/CX=0 indicate a commad,1 is data
		sclb(1);           //clk set to 1 to transfer bit
		for(i=0;i<8;i++)
		{
			 sclb(0);
			 if (y&0x80)
			 {
					sdi(1);
			 }
			 else
			 {
				sdi(0);
			 }
			 sclb(1);
		   y=y<<1;
		}
		csb(1); 
}
//***************************************************************
void write_data(unsigned char w) // (uchar w, uchar v)
{
		 unsigned char i;
	   csb(0);
		 sclb(0);
		 sdi(1);
		 sclb(1);
		 for(i=0;i<8;i++)
		 {
			   sclb(0);
				 if (w&0x80)
				 {
						sdi(1);
				 }
				 else
				 {
						 sdi(0);
				 }		
			   sclb(1);
			   w=w<<1;
		 }
		csb(1); 
}
//*******************************************
void EnterSleep(void)
{
    write_command(0x28);
    CPU_TS_Tmr_Delay_US(10000);
    write_command(0x10);
}
//*********************************************************
void ExitSleep(void)
{
    write_command(0x11);
    CPU_TS_Tmr_Delay_US(120000);
    write_command(0x29);
}

/**********************LCD***************************/
void lcd_init(void)
{
    register rt_base_t level;
    /* disable interrupt */
    level = rt_hw_interrupt_disable();
	  LCD_RST_INIT()
	  LCD_SPI_CS_INIT() 
	  LCD_SPI_CLK_INIT()
    LCD_SPI_SDO_INIT()
    CPU_TS_Tmr_Delay_MS(100);
	  csb(1); 
    CPU_TS_Tmr_Delay_MS(20);
	  reset(0);
	  CPU_TS_Tmr_Delay_MS(10);
    reset(1);
    CPU_TS_Tmr_Delay_MS(120);
		//**************************************  
		write_command(0xFF);
		write_data(0x77);
		write_data(0x01);
		write_data(0x00);
		write_data(0x00);
		write_data(0x13);
		write_command(0xEF);
		write_data(0x08);
		write_command(0xFF);
		write_data(0x77);
		write_data(0x01);
		write_data(0x00);
		write_data(0x00);
		write_data(0x10);
		write_command(0xC0);
		write_data(0x3B);
		write_data(0x00);
		write_command(0xC1);
		write_data(0x10);
		write_data(0x0C);
		write_command(0xC2);  //Inversion selection
		write_data(0x31);     //31-2dot ,37-Column 
		write_data(0x0A);
		write_command(0xC3); //SET RGB MODE
		write_data(0x02);    //02-DE MODE ,82-HV MODE	 PCLK N
		write_data(0x00);
		write_data(0x00);
		write_command(0xCC);
		write_data(0x10);
		write_command(0xCD);
		write_data(0x08);
		//**********GAMMA SET***************//
		write_command(0xB0);
		write_data(0x40);
		write_data(0x0E);
		write_data(0x58);
		write_data(0x0E);
		write_data(0x12);
		write_data(0x08);
		write_data(0x0C);
		write_data(0x09);
		write_data(0x09);
		write_data(0x27);
		write_data(0x07);
		write_data(0x18);
		write_data(0x15);
		write_data(0x78);
		write_data(0x26);
		write_data(0xC7);
		write_command(0xB1);
		write_data(0x40);
		write_data(0x13);
		write_data(0x5B);
		write_data(0x0D);
		write_data(0x11);
		write_data(0x06);
		write_data(0x0A);
		write_data(0x08);
		write_data(0x08);
		write_data(0x26);
		write_data(0x03);
		write_data(0x13);
		write_data(0x12);
		write_data(0x79);
		write_data(0x28);
		write_data(0xC9);
		/*-----------------------------End Gamma Setting------------------------------*/
		/*------------------------End Display Control setting-------------------------*/
		/*-----------------------------Bank0 Setting  End-----------------------------*/
		/*-------------------------------Bank1 Setting--------------------------------*/
		/*--------------------- Power Control Registers Initial ----------------------*/
		write_command(0xFF);
		write_data(0x77);
		write_data(0x01);
		write_data(0x00);
		write_data(0x00);
		write_data(0x11);
		write_command(0xB0);
		write_data(0x6D);//30
		/*--------------------------------Vcom Setting--------------------------------*/
		write_command(0xB1);
		write_data(0x38);//VOCM
		/*------------------------------End Vcom Setting------------------------------*/
		write_command(0xB2);
		write_data(0x81);//84
		write_command(0xB3);
		write_data(0x80);
		write_command(0xB5);
		write_data(0x4E);//4E
		write_command(0xB7);
		write_data(0x85);
		write_command(0xB8);
		write_data(0x20);
		write_command(0xC1);
		write_data(0x78);
		write_command(0xC2);
		write_data(0x78);
		write_command(0xD0);
		write_data(0x88);
		/*--------------------End Power Control Registers Initial --------------------*/
		//********GIP SET********************///
		write_command(0xE0);
		write_data(0x00);
		write_data(0x00);
		write_data(0x02);
		write_command(0xE1);
		write_data(0x06);
		write_data(0x30);
		write_data(0x08);
		write_data(0x30);
		write_data(0x05);
		write_data(0x30);
		write_data(0x07);
		write_data(0x30);
		write_data(0x00);
		write_data(0x33);
		write_data(0x33);
		write_command(0xE2);
		write_data(0x11);
		write_data(0x11);
		write_data(0x33);
		write_data(0x33);
		write_data(0xF4);
		write_data(0x00);
		write_data(0x00);
		write_data(0x00);
		write_data(0xF4);
		write_data(0x00);
		write_data(0x00);
		write_data(0x00);
		write_command(0xE3);
		write_data(0x00);
		write_data(0x00);
		write_data(0x11);
		write_data(0x11);
		write_command(0xE4);
		write_data(0x44);
		write_data(0x44);
		write_command(0xE5);
		write_data(0x0D);
		write_data(0xF5);
		write_data(0x30);
		write_data(0xF0);
		write_data(0x0F);
		write_data(0xF7);
		write_data(0x30);
		write_data(0xF0);
		write_data(0x09);
		write_data(0xF1);
		write_data(0x30);
		write_data(0xF0);
		write_data(0x0B);
		write_data(0xF3);
		write_data(0x30);
		write_data(0xF0);
		write_command(0xE6);
		write_data(0x00);
		write_data(0x00);
		write_data(0x11);
		write_data(0x11);
		write_command(0xE7);
		write_data(0x44);
		write_data(0x44);
		write_command(0xE8);
		write_data(0x0C);
		write_data(0xF4);
		write_data(0x30);
		write_data(0xF0);
		write_data(0x0E);
		write_data(0xF6);
		write_data(0x30);
		write_data(0xF0);
		write_data(0x08);
		write_data(0xF0);
		write_data(0x30);
		write_data(0xF0);
		write_data(0x0A);
		write_data(0xF2);
		write_data(0x30);
		write_data(0xF0);
		write_command(0xE9);
		write_data(0x36);
		write_data(0x01);
		write_command(0xEB);
		write_data(0x00);
		write_data(0x01);
		write_data(0xE4);
		write_data(0xE4);
		write_data(0x44);
		write_data(0x88);
		write_data(0x40);
		write_command(0xED);
		write_data(0xFF);
		write_data(0x45);
		write_data(0x67);
		write_data(0xFA);
		write_data(0x01);
		write_data(0x2B);
		write_data(0xCF);
		write_data(0xFF);
		write_data(0xFF);
		write_data(0xFC);
		write_data(0xB2);
		write_data(0x10);
		write_data(0xAF);
		write_data(0x76);
		write_data(0x54);
		write_data(0xFF);
		write_command(0xEF);
		write_data(0x10);
		write_data(0x0D);
		write_data(0x04);
		write_data(0x08);
		write_data(0x3F);
		write_data(0x1F);
		write_command(0xFF);
		write_data(0x77);
		write_data(0x01);
		write_data(0x00);
		write_data(0x00);
		write_data(0x00);
		write_command(0x3A);
		write_data(0x50);
		write_command(0x11);
		CPU_TS_Tmr_Delay_MS(120);
		write_command(0x29);
		CPU_TS_Tmr_Delay_MS(25);
		write_command(0x35);
		write_data(0x00);
		
		#if 0		
		//SPI¸ñÊ½
		write_command (0xFF);
		write_data (0x77);
		write_data (0x01);
		write_data (0x00);
		write_data (0x00);
		write_data (0x12);

		write_command (0xD1);
		write_data (0x81);// bist en

		write_command (0xD2);
		write_data (0x06);
		// test pattern
		#endif
		rt_hw_interrupt_enable(level);
}

