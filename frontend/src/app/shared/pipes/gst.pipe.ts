import { Pipe, PipeTransform } from '@angular/core';

export interface GstResult {
  rate: number;
  amount: number;
  total: number;
}

@Pipe({ name: 'gst', standalone: true })
export class GstPipe implements PipeTransform {
  transform(basePricePerNight: number): GstResult {
    const rate = basePricePerNight < 7500 ? 0.12 : 0.18;
    const amount = basePricePerNight * rate;
    return { rate, amount, total: basePricePerNight + amount };
  }
}
