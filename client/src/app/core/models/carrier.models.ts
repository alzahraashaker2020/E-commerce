export function carrierStateLabel(value:string):string {
  return ({Offered:'Dispatch offered',Accepted:'Dispatch assigned',PickedUp:'Shipment picked up',Failed:'Delivery attempt failed',ReportedDelivered:'Delivery reported',Cancelled:'Dispatch cancelled',Closed:'Dispatch closed'} as Record<string,string>)[value]||value;
}
export function carrierActionLabel(value:string):string {
  return ({Publish:'Dispatch published',Apply:'Carrier application submitted',SelectBid:'Carrier offer selected',Accept:'Carrier invitation accepted',Decline:'Carrier invitation declined',WithdrawBid:'Carrier application withdrawn',Pickup:'Shipment picked up',ReportFailed:'Delivery attempt failed',ReportDelivered:'Delivery reported',Cancel:'Dispatch cancelled',Close:'Dispatch closed'} as Record<string,string>)[value]||value;
}
