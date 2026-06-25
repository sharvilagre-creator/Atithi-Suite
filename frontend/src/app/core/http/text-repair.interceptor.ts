import { HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { map } from 'rxjs/operators';
import { normalizeMojibakePayload } from '../text/mojibake.util';

export const textRepairInterceptor: HttpInterceptorFn = (request, next) =>
  next(request).pipe(
    map(event => {
      if (!(event instanceof HttpResponse)) {
        return event;
      }

      if (request.responseType === 'blob' || request.responseType === 'arraybuffer') {
        return event;
      }

      const normalizedBody = normalizeMojibakePayload(event.body);
      return normalizedBody === event.body ? event : event.clone({ body: normalizedBody });
    })
  );
