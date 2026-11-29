// Default implementation for type-checking and browsers. Platform bundlers pick
// `download-error-report.native.ts` on iOS/Android and `.web.ts` in the browser.
export { downloadErrorReport } from './download-error-report.web-impl'
